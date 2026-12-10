using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
#if TRIAL_BUILD
using ANLAbel.App.Services;
#endif

namespace ANLAbel.App;

public partial class App : Application
{
#if TRIAL_BUILD
    private readonly TrialLicenseService _trialService = new();
    private DispatcherTimer? _trialTimer;
#endif

    protected override void OnStartup(StartupEventArgs e)
    {
        RegisterGlobalExceptionHandlers();
        base.OnStartup(e);
#if TRIAL_BUILD
        var result = _trialService.Check();
        if (!result.IsAllowed)
        {
            if (result.Status == TrialCheckStatus.StorageError || !ShowActivationDialog(null))
            {
                if (result.Status == TrialCheckStatus.StorageError) ShowBlockedMessage(result);
                Shutdown(2);
                return;
            }
            result = _trialService.Check();
        }
#endif

        var window = new MainWindow();
        MainWindow = window;
#if TRIAL_BUILD
        ApplyLicenseDisplay(window, result);
        window.ActivationButton.Visibility = Visibility.Visible;
        window.ActivationButton.Click += (_, _) => ShowActivationDialog(window);
#endif
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        window.Show();

#if TRIAL_BUILD
        if (result.IsFirstRun)
        {
            MessageBox.Show(
                "Bản dùng thử ANLAbel đã bắt đầu và có hiệu lực trong 7 ngày. Bạn có thể kích hoạt bất cứ lúc nào bằng nút Kích hoạt trên thanh tiêu đề.",
                "ANLAbel — Bản dùng thử 7 ngày", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        _trialTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(5) };
        _trialTimer.Tick += (_, _) => RecheckLicense();
        _trialTimer.Start();
#endif
    }

#if TRIAL_BUILD
    private bool ShowActivationDialog(Window? owner)
    {
        var dialog = new ActivationWindow(_trialService);
        if (owner is not null) dialog.Owner = owner;
        if (dialog.ShowDialog() != true) return false;
        if (MainWindow is MainWindow main) ApplyLicenseDisplay(main, _trialService.Check());
        return true;
    }

    private void RecheckLicense()
    {
        var result = _trialService.Check();
        if (result.IsAllowed)
        {
            if (MainWindow is MainWindow main) ApplyLicenseDisplay(main, result);
            return;
        }

        _trialTimer?.Stop();
        if (ShowActivationDialog(MainWindow))
        {
            _trialTimer?.Start();
            return;
        }
        Shutdown(2);
    }

    private static void ApplyLicenseDisplay(MainWindow window, TrialCheckResult result)
    {
        if (result.IsActivated)
        {
            if (result.ActivationExpiresUtc is { } expiresUtc)
            {
                // Key kích hoạt có thời hạn (vd. license 6 tháng/1 năm cấp cho bản trial) —
                // phải hiện rõ còn bao lâu, không được gộp chung với "Đã kích hoạt" vĩnh viễn
                // như trước, nếu không người dùng sẽ không biết key sắp hết hạn.
                var daysLeft = Math.Max(0, (int)Math.Ceiling((expiresUtc - DateTimeOffset.UtcNow).TotalDays));
                window.Title = $"ANLAbel - Label Designer v0.266 — Đã kích hoạt, còn {daysLeft} ngày (hết hạn {expiresUtc.ToLocalTime():dd/MM/yyyy})";
                window.BuildChannelText.Text = $"LICENSED · còn {daysLeft} ngày · v0.266";
            }
            else
            {
            window.Title = "ANLAbel - Label Designer v0.266 — Đã kích hoạt (vĩnh viễn)";
            window.BuildChannelText.Text = "LICENSED · Vĩnh viễn · v0.266";
            }
        }
        else
        {
            var days = Math.Max(1, (int)Math.Ceiling(result.Remaining.TotalDays));
            window.Title = $"ANLAbel - Label Designer v0.266 — Dùng thử còn {days} ngày";
            window.BuildChannelText.Text = "TRIAL 7 NGÀY · v0.266";
        }
    }

    private static void ShowBlockedMessage(TrialCheckResult result)
    {
        var message = result.ErrorMessage ?? "ANLAbel 无法安全验证授权状态。";
        MessageBox.Show(message, "ANLAbel — 授权", MessageBoxButton.OK, MessageBoxImage.Stop);
    }
#endif

    private void RegisterGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += (_, args) =>
        {
            var logPath = WriteCrashLog("DispatcherUnhandledException", args.Exception);
            args.Handled = true;
            var locationNote = string.IsNullOrWhiteSpace(logPath) ? string.Empty : $"\n\n日志已保存至：{logPath}";
            MessageBox.Show(
                $"操作过程中发生未处理的异常，已拦截以防止程序闪退：\n\n{args.Exception.Message}{locationNote}",
                "ANLAbel - 异常保护",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex)
            {
                WriteCrashLog("AppDomain.UnhandledException", ex);
            }
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            WriteCrashLog("TaskScheduler.UnobservedTaskException", args.Exception);
            args.SetObserved();
        };
    }

    private static string? WriteCrashLog(string source, Exception ex)
    {
        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "ANLAbel",
                "logs");
            Directory.CreateDirectory(dir);
            var logPath = Path.Combine(dir, "crash.log");
            var entry = $"[{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}] {source}{Environment.NewLine}{ex}{Environment.NewLine}{new string('-', 60)}{Environment.NewLine}";
            File.AppendAllText(logPath, entry);
            return logPath;
        }
        catch
        {
            return null;
        }
    }
}
