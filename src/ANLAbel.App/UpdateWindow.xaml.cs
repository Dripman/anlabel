using System.Windows;
using System.Windows.Media;
using ANLAbel.App.Services;
using ANLAbel.Core.Updates;

namespace ANLAbel.App;

public partial class UpdateWindow : Window
{
    private readonly AppUpdateService _updateService = new();
    private readonly string _currentVersion;
    private UpdateCheckResult? _checkResult;
    private CancellationTokenSource? _downloadCts;

    public UpdateWindow(string? currentVersion = null)
    {
        InitializeComponent();
        _currentVersion = currentVersion
            ?? System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(2)
            ?? "0.258";
        CurrentVersionText.Text = $"v{_currentVersion}";
        Loaded += UpdateWindow_Loaded;
        Closing += UpdateWindow_Closing;
    }

    private async void UpdateWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await PerformUpdateCheckAsync();
    }

    private void UpdateWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _downloadCts?.Cancel();
    }

    private async Task PerformUpdateCheckAsync()
    {
        CheckAgainButton.IsEnabled = false;
        InstallButton.IsEnabled = false;
        LatestVersionText.Text = "正在检查...";
        ReleaseDateText.Text = string.Empty;
        ReleaseNotesText.Text = "正在从 GitHub 获取发行说明...";
        DownloadProgressSection.Visibility = Visibility.Collapsed;

        SetStatusBadge("正在检查...", "#1464D2", "#EAF3FF", "#B7D7FF");

        _checkResult = await _updateService.CheckForUpdatesAsync(_currentVersion);

        CheckAgainButton.IsEnabled = true;

        if (_checkResult.Status == UpdateStatus.UpdateAvailable && _checkResult.LatestRelease is { } release)
        {
            LatestVersionText.Text = $"v{release.VersionString}";
            if (release.PublishedAt is { } pub)
            {
                ReleaseDateText.Text = $"发布时间: {pub.ToLocalTime():yyyy-MM-dd HH:mm}";
            }

            ReleaseNotesText.Text = string.IsNullOrWhiteSpace(release.ReleaseNotes)
                ? (string.IsNullOrWhiteSpace(release.Title) ? "暂无详细更新说明。" : release.Title)
                : release.ReleaseNotes;

            SetStatusBadge("发现新版本!", "#059669", "#ECFDF5", "#A7F3D0");
            InstallButton.IsEnabled = true;
        }
        else if (_checkResult.Status == UpdateStatus.UpToDate)
        {
            var releaseVer = _checkResult.LatestRelease?.VersionString ?? _currentVersion;
            LatestVersionText.Text = $"v{releaseVer}";
            if (_checkResult.LatestRelease?.PublishedAt is { } pub)
            {
                ReleaseDateText.Text = $"发布时间: {pub.ToLocalTime():yyyy-MM-dd HH:mm}";
            }

            ReleaseNotesText.Text = $"您当前使用的已是最新版本的 ANLAbel (v{_currentVersion})，暂无可用更新。";
            SetStatusBadge("已是最新", "#0284C7", "#F0F9FF", "#BAE6FD");
            InstallButton.IsEnabled = false;
        }
        else if (_checkResult.Status == UpdateStatus.Offline)
        {
            LatestVersionText.Text = "无网络连接";
            ReleaseNotesText.Text = "无法连接到 GitHub 服务器，请检查您的网络连接后重试。";
            SetStatusBadge("离线", "#D97706", "#FFFBEB", "#FDE68A");
            InstallButton.IsEnabled = false;
        }
        else
        {
            LatestVersionText.Text = "检查失败";
            ReleaseNotesText.Text = _checkResult.ErrorMessage ?? "从 GitHub 检查更新时发生错误，请稍后重试或在浏览器中打开发行页面。";
            SetStatusBadge("检查出错", "#DC2626", "#FEF2F2", "#FECACA");
            InstallButton.IsEnabled = false;
        }
    }

    private void SetStatusBadge(string text, string fgHex, string bgHex, string borderHex)
    {
        StatusBadgeText.Text = text;
        StatusBadgeText.Foreground = (SolidColorBrush)new BrushConverter().ConvertFromString(fgHex)!;
        StatusBadge.Background = (SolidColorBrush)new BrushConverter().ConvertFromString(bgHex)!;
        StatusBadge.BorderBrush = (SolidColorBrush)new BrushConverter().ConvertFromString(borderHex)!;
    }

    private async void InstallButton_Click(object sender, RoutedEventArgs e)
    {
        var release = _checkResult?.LatestRelease;
        var asset = release?.InstallerAsset;

        if (asset is null || string.IsNullOrWhiteSpace(asset.DownloadUrl))
        {
            var result = MessageBox.Show(
                "此发行版本中未找到自动安装包 (.exe)。\n是否打开 GitHub 页面手动下载？",
                "下载更新",
                MessageBoxButton.YesNo,
                MessageBoxImage.Information);

            if (result == MessageBoxResult.Yes)
            {
                AppUpdateService.OpenReleasePage(release?.HtmlUrl);
            }
            return;
        }

        InstallButton.IsEnabled = false;
        CheckAgainButton.IsEnabled = false;
        CloseButton.IsEnabled = false;
        DownloadProgressSection.Visibility = Visibility.Visible;
        DownloadProgressBar.Value = 0;
        ProgressPercentText.Text = "0%";
        ProgressStatusText.Text = $"正在下载 {asset.Name}...";
        ProgressDetailText.Text = $"文件大小: {asset.FormattedSize}";

        _downloadCts = new CancellationTokenSource();

        var progress = new Progress<(long downloadedBytes, long totalBytes, double percent)>(p =>
        {
            DownloadProgressBar.Value = p.percent;
            ProgressPercentText.Text = $"{p.percent:0.#}%";
            var downMB = p.downloadedBytes / (1024.0 * 1024.0);
            var totalMB = p.totalBytes / (1024.0 * 1024.0);
            ProgressDetailText.Text = $"{downMB:0.##} MB / {totalMB:0.##} MB";
        });

        try
        {
            var filePath = await _updateService.DownloadUpdateAsync(asset, progress, _downloadCts.Token);

            ProgressStatusText.Text = "下载完成！正在启动安装程序...";
            ProgressPercentText.Text = "100%";

            var confirm = MessageBox.Show(
                $"更新包已成功下载 ({asset.Name})。\n\n应用程序将关闭以安装新版本，是否继续？",
                "更新 ANLAbel",
                MessageBoxButton.OKCancel,
                MessageBoxImage.Question);

            if (confirm == MessageBoxResult.OK)
            {
                if (!AppUpdateService.LaunchInstaller(filePath, closeAppOnLaunch: true))
                {
                    MessageBox.Show(
                        $"无法自动启动安装程序：\n{filePath}\n\n请手动打开该文件进行安装。",
                        "启动安装程序失败",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }
            else
            {
                CloseButton.IsEnabled = true;
                InstallButton.IsEnabled = true;
                CheckAgainButton.IsEnabled = true;
            }
        }
        catch (OperationCanceledException)
        {
            ProgressStatusText.Text = "已取消下载更新。";
            CloseButton.IsEnabled = true;
            InstallButton.IsEnabled = true;
            CheckAgainButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            ProgressStatusText.Text = "下载更新失败。";
            ProgressDetailText.Text = ex.Message;
            CloseButton.IsEnabled = true;
            InstallButton.IsEnabled = true;
            CheckAgainButton.IsEnabled = true;

            var result = MessageBox.Show(
                $"无法下载更新: {ex.Message}\n\n是否打开 GitHub 页面从浏览器直接下载？",
                "下载更新出错",
                MessageBoxButton.YesNo,
                MessageBoxImage.Error);

            if (result == MessageBoxResult.Yes)
            {
                AppUpdateService.OpenReleasePage(release?.HtmlUrl);
            }
        }
    }

    private void GitHubButton_Click(object sender, RoutedEventArgs e)
    {
        AppUpdateService.OpenReleasePage(_checkResult?.LatestRelease?.HtmlUrl);
    }

    private async void CheckAgainButton_Click(object sender, RoutedEventArgs e)
    {
        await PerformUpdateCheckAsync();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
