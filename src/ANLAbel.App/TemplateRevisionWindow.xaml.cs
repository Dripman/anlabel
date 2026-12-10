using System.IO;
using System.Windows;
using ANLAbel.App.ViewModels;
using ANLAbel.Project.SaveLoad;

namespace ANLAbel.App;

public partial class TemplateRevisionWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly ProjectRevisionService _revisionService;
    private readonly string _filePath;
    private bool _busy;

    public TemplateRevisionWindow(MainViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        _viewModel = viewModel;
        _revisionService = new ProjectRevisionService();
        _filePath = string.IsNullOrWhiteSpace(viewModel.CurrentFilePath)
            ? string.Empty
            : Path.GetFullPath(viewModel.CurrentFilePath);
        InitializeComponent();
        Loaded += async (_, _) => await RefreshAsync();
    }

    private ProjectRevisionEntry? SelectedEntry => RevisionGrid.SelectedItem as ProjectRevisionEntry;

    private async Task RefreshAsync()
    {
        if (string.IsNullOrWhiteSpace(_filePath))
        {
            StatusText.Text = "请先保存当前模板；未命名的文档暂无修订历史记录。";
            RevisionGrid.ItemsSource = Array.Empty<ProjectRevisionEntry>();
            DiffTextBox.Text = "暂无可用的主文件/备份对比记录。";
            RestoreButton.IsEnabled = false;
            return;
        }

        SetBusy(true);
        try
        {
            var entries = await _revisionService.ListAllAsync(_filePath);
            RevisionGrid.ItemsSource = entries;
            var diff = await _revisionService.CompareAsync(_filePath);
            var audit = await _revisionService.ListAuditAsync(_filePath);
            var latestAudit = audit.FirstOrDefault();
            DiffTextBox.Text = diff.DetailsText
                + Environment.NewLine
                + Environment.NewLine
                + $"主文件哈希: {FormatHash(diff.PrimaryHash)}"
                + Environment.NewLine
                + $"备份哈希: {FormatHash(diff.BackupHash)}"
                + Environment.NewLine
                + Environment.NewLine
                + $"归档审计事件数: {audit.Count}"
                + (latestAudit is null
                    ? string.Empty
                    : Environment.NewLine + $"最近事件: {latestAudit.Event} ({latestAudit.TimestampUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss})");
            StatusText.Text = $"已检查 {Path.GetFileName(_filePath)} 的 {entries.Count} 条已提交修订记录。";
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            StatusText.Text = $"修订检查失败: {exception.Message}";
            RevisionGrid.ItemsSource = Array.Empty<ProjectRevisionEntry>();
            DiffTextBox.Text = $"差异检查失败: {exception.Message}";
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        RefreshButton.IsEnabled = !busy;
        RestoreButton.IsEnabled = !busy && SelectedEntry?.CanRestore == true;
    }

    private void RevisionGrid_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        RestoreButton.IsEnabled = !_busy && SelectedEntry?.CanRestore == true;
    }

    private async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        await RefreshAsync();
    }

    private async void Restore_Click(object sender, RoutedEventArgs e)
    {
        var selected = SelectedEntry;
        if (_busy || selected is null || !selected.CanRestore)
        {
            return;
        }

        var confirmation = MessageBox.Show(
            this,
            "确定要将所选已校验的修订恢复为当前模板吗？当前主文件将移至备份槽位并归档，且当前打开的文档会重新加载，未保存的修改将被丢弃。",
            "确认模板回滚",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirmation != MessageBoxResult.Yes)
        {
            return;
        }

        SetBusy(true);
        try
        {
            var result = await _revisionService.RestoreRevisionAsync(_filePath, selected.Path);
            await _viewModel.OpenAsync(_filePath);
            await _viewModel.RefreshPrinterQueueStatusAsync();
            StatusText.Text = $"已从所选修订恢复 {result.TemplateName}。原主文件已保留为备份和归档。";
            await RefreshAsync();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            StatusText.Text = $"回滚失败: {exception.Message}";
            MessageBox.Show(this, exception.Message, "回滚失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private static string FormatHash(string hash)
        => string.IsNullOrWhiteSpace(hash) ? "不可用" : hash;
}
