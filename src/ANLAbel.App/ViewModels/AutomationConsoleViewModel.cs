using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Collections.ObjectModel;
using ANLAbel.Data.Automation;

namespace ANLAbel.App.ViewModels;

/// <summary>
/// P8 M0 local evidence projection. It intentionally owns no watcher or print path.
/// </summary>
public sealed class AutomationConsoleViewModel : INotifyPropertyChanged
{
    private readonly Func<FileDropClaimLedger> _ledgerFactory;
    private readonly Func<FileDropTriggerConfigurationStore> _configurationStoreFactory;
    private readonly Func<FileDropLifecycleStore> _lifecycleStoreFactory;
    private string _lifecycleStatus = "已停止 — 未安装或未布防文件投递运行器。";
    private string _configurationStatus = "当前没有激活的本地触发器配置。此控制台无法消费文件或提交打印作业。";
    private string _eventStatus = "尚未记录任何持久化自动化事件。";
    private string _eventDetail = "自动化事件仅作为本地指纹凭据保留；不显示原始负载与路径。";
    public ObservableCollection<AutomationEvidenceRow> RecentEvents { get; } = [];

    public AutomationConsoleViewModel(Func<FileDropClaimLedger>? ledgerFactory = null, Func<FileDropTriggerConfigurationStore>? configurationStoreFactory = null, Func<FileDropLifecycleStore>? lifecycleStoreFactory = null)
    {
        _ledgerFactory = ledgerFactory ?? new Func<FileDropClaimLedger>(() => new FileDropClaimLedger(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ANLAbel",
            "automation-claims.jsonl")));
        _configurationStoreFactory = configurationStoreFactory ?? new Func<FileDropTriggerConfigurationStore>(() => new FileDropTriggerConfigurationStore(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ANLAbel",
            "automation-trigger.json")));
        _lifecycleStoreFactory = lifecycleStoreFactory ?? new Func<FileDropLifecycleStore>(() => new FileDropLifecycleStore(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ANLAbel",
            "automation-lifecycle.jsonl")));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public string LifecycleStatus { get => _lifecycleStatus; private set => Set(ref _lifecycleStatus, value); }
    public string ConfigurationStatus { get => _configurationStatus; private set => Set(ref _configurationStatus, value); }
    public string EventStatus { get => _eventStatus; private set => Set(ref _eventStatus, value); }
    public string EventDetail { get => _eventDetail; private set => Set(ref _eventDetail, value); }

    public void Refresh()
    {
        try
        {
            var events = _ledgerFactory().ReadValid(out var diagnostics);
            var lifecycle = _lifecycleStoreFactory().ReadValid(out var lifecycleDiagnostics);
            LifecycleStatus = lifecycleDiagnostics.Count != 0
                ? "错误 — 本地自动化生命周期日志需要修复。"
                : lifecycle.LastOrDefault()?.State is "Running" or "运行中"
                    ? "已停止 — 先前的仅检测监听器已随应用程序关闭而结束；请显式启动以重新布防。"
                    : lifecycle.LastOrDefault() is { } latest
                        ? $"{latest.State} — {latest.Detail}"
                        : "已停止 — 未安装或未布防文件投递运行器。";
            var configuration = _configurationStoreFactory().Read(out var configurationDiagnostic);
            ConfigurationStatus = configurationDiagnostic is not null
                ? $"本地触发器配置需要修复: {configurationDiagnostic}"
                : configuration is null
                    ? "当前没有激活的本地触发器配置。此控制台无法消费文件或提交打印作业。"
                    : DescribeConfiguration(configuration);
            if (diagnostics.Count != 0)
            {
                RecentEvents.Clear();
                EventStatus = "自动化审计日志需要修复后才能继续认领。";
                EventDetail = diagnostics[0];
                return;
            }

            EventStatus = events.Count == 0
                ? "尚未记录任何持久化自动化事件。"
                : $"本地认领账本: {events.Count} 条事件流转，{events.Select(item => item.Identity.EventId).Distinct().Count()} 个来源标识。";
            EventDetail = events.Count == 0
                ? "自动化事件仅作为本地指纹凭据保留；不显示原始负载与路径。"
                : $"最新持久化结果: {events[^1].To}。此控制台不会创建任何打印作业。";
            RecentEvents.Clear();
            foreach (var item in events.TakeLast(20).Reverse())
                RecentEvents.Add(new AutomationEvidenceRow(item.TimestampUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"), item.To.ToString(), item.Identity.EventId[..12], item.Reason));
        }
        catch (Exception ex)
        {
            LifecycleStatus = "错误 — 无法读取本地自动化凭据。";
            EventStatus = "自动化凭据不可用。";
            EventDetail = ex.Message;
        }
    }

    public void ReportLifecycle(string status) => LifecycleStatus = status;

    private static string DescribeConfiguration(FileDropTriggerConfigurationSnapshot snapshot)
    {
        var configuration = snapshot.Configuration;
        var readiness = ANLAbel.Core.Automation.FileDropTriggerConfigurationContract.TryValidateDispatchBinding(configuration, out var error)
            ? "调度绑定已完整，但尚未安装调度执行器。"
            : $"尚未具备调度条件: {error}";
        return $"{configuration.Name} ({configuration.Pattern}) 已保存，当前状态：{(configuration.Enabled ? "已启用" : "已禁用")}。运行器仍未布防；指纹 {snapshot.ConfigurationFingerprint[..12]}。{readiness}";
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        return true;
    }
}

public sealed record AutomationEvidenceRow(string LocalTime, string State, string EventFingerprint, string Reason);
