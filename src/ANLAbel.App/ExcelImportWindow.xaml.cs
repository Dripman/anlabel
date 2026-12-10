using System.IO;
using System.Windows;
using System.Windows.Input;
using ANLAbel.App.ViewModels;
using ANLAbel.Data.Excel;
using Microsoft.Win32;

namespace ANLAbel.App;

public partial class ExcelImportWindow : Window
{
    private readonly MainViewModel _viewModel;
    private CancellationTokenSource? _cts;

    public ExcelImportWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
    }

    private async void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "导入 Excel 或 CSV 数据",
            Filter = "数据文件 (*.xlsx;*.xlsm;*.csv)|*.xlsx;*.xlsm;*.csv|Excel 工作簿 (*.xlsx;*.xlsm)|*.xlsx;*.xlsm|CSV 文件 (*.csv)|*.csv|所有文件 (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var browseButton = sender as UIElement;
        if (browseButton is not null)
        {
            browseButton.IsEnabled = false;
        }

        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        CancelButton.Visibility = Visibility.Visible;
        Mouse.OverrideCursor = Cursors.Wait;

        try
        {
            // Reading sheet names + header-row preview touches the file on disk (can be slow
            // for large workbooks, network/OneDrive paths, or a file locked open in Excel), so
            // it must run off the UI thread or the window appears frozen. Both are read from a
            // single file open (bug fix 2026-07-03: opening an .xlsx parses the whole workbook
            // regardless of how little of it you read, so reading sheets and preview rows in
            // two separate opens silently doubled the wait — invisible to the user because no
            // wait cursor/Cancel button was shown for the second open, which on a slow machine
            // looked exactly like the app freezing).
            var token = _cts.Token;
            IReadOnlyList<ExcelSheetPreview> sheetPreviews;
            try
            {
                sheetPreviews = await _viewModel.ExcelDataService.GetSheetsWithPreviewAsync(dialog.FileName, cancellationToken: token);
            }
            catch (ExcelDataReadException)
            {
                // Preview failed outright (corrupt file, etc.) — fall back to the sheet-names-only
                // path so the user still gets the real error from ImportExcelAsync below instead
                // of a preview-specific message that hides the actual problem.
                var sheets = await _viewModel.GetExcelSheetNamesAsync(dialog.FileName, token);
                sheetPreviews = sheets.Select(name => new ExcelSheetPreview(name, Array.Empty<ExcelPreviewRow>())).ToArray();
            }

            Mouse.OverrideCursor = null;
            CancelButton.Visibility = Visibility.Collapsed;
            var sheetDialog = new ExcelSheetWindow(sheetPreviews.Select(s => s.SheetName)) { Owner = this };
            if (sheetDialog.ShowDialog() != true || string.IsNullOrWhiteSpace(sheetDialog.SelectedSheetName))
            {
                return;
            }

            // Let the user point at the real header row instead of always assuming row 1
            // (database-plan.md Giai đoạn 3 item 8) — already-read preview rows, no extra I/O.
            var headerRow = 1;
            var previewRows = sheetPreviews.FirstOrDefault(s => s.SheetName == sheetDialog.SelectedSheetName)?.Rows ?? Array.Empty<ExcelPreviewRow>();
            if (previewRows.Count > 1)
            {
                var headerRowDialog = new ExcelHeaderRowWindow(previewRows, previewRows[0].RowNumber) { Owner = this };
                if (headerRowDialog.ShowDialog() != true)
                {
                    return;
                }

                headerRow = headerRowDialog.SelectedHeaderRow;
            }

            Mouse.OverrideCursor = Cursors.Wait;
            CancelButton.Visibility = Visibility.Visible;
            _viewModel.Template.DatabaseConfig.HeaderRowIndex = headerRow;
            await _viewModel.ImportExcelAsync(dialog.FileName, sheetDialog.SelectedSheetName, token);
        }
        catch (OperationCanceledException)
        {
            // User cancelled – silently return
        }
        catch (IOException ex)
        {
            MessageBox.Show(this, $"无法读取 Excel 文件。请先在 Excel 中关闭该文件后重试。\n\n{ex.Message}", "导入失败", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        catch (TimeoutException)
        {
            // Safety net (bug fix 2026-07-03, second round): guarantees the UI always recovers
            // instead of staying frozen indefinitely if something inside the Excel read gets
            // stuck — reported on a weak machine even after switching to ExcelDataReader.
            MessageBox.Show(
                this,
                "读取此 Excel 文件耗时过长，已自动中止。在性能较弱或负载较高的电脑上可能发生此情况。请关闭其他程序后重试，或尝试较小的文件。",
                "导入超时",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "导入失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            _cts?.Dispose();
            _cts = null;
            Mouse.OverrideCursor = null;
            CancelButton.Visibility = Visibility.Collapsed;
            if (browseButton is not null)
            {
                browseButton.IsEnabled = true;
            }
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        _cts?.Cancel();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
