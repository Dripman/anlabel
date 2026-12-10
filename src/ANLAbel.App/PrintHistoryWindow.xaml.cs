using System.Windows;
using ANLAbel.App.ViewModels;
namespace ANLAbel.App;
public partial class PrintHistoryWindow : Window
{
    private readonly PrintHistoryViewModel _viewModel; private readonly Action _openCenter;
    public PrintHistoryWindow(MainViewModel main, Action openCenter) { InitializeComponent(); _openCenter = openCenter; _viewModel = new PrintHistoryViewModel(main.ReadPrintHistorySnapshotAsync); DataContext = _viewModel; }
    private async void Window_Loaded(object sender, RoutedEventArgs e) { Loaded -= Window_Loaded; await SafeRefreshAsync(); }
    private async void Refresh_Click(object sender, RoutedEventArgs e) => await SafeRefreshAsync();
    private async Task SafeRefreshAsync() { try { await _viewModel.RefreshAsync(); } catch (Exception ex) { MessageBox.Show(this, $"刷新打印历史失败：{ex.Message}", "打印历史", MessageBoxButton.OK, MessageBoxImage.Warning); } }
    private void Center_Click(object sender, RoutedEventArgs e) { _openCenter(); Activate(); }
    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}
