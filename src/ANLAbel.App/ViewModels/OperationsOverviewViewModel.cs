using System.ComponentModel;
using System.Runtime.CompilerServices;
using ANLAbel.Data.PrintLogs;

namespace ANLAbel.App.ViewModels;

public sealed record OperationsQueueEvidence(
    string RequestedName,
    bool IsAvailable,
    string CanonicalName,
    string ErrorMessage,
    DateTimeOffset ObservedAtUtc);

/// <summary>
/// Immutable-at-apply projection for the local Operations Overview. Source
/// owners remain MainViewModel and the durable print event log; this type only
/// coordinates a bounded read and rejects stale refresh results.
/// </summary>
public sealed class OperationsOverviewViewModel : INotifyPropertyChanged
{
    private readonly Func<CancellationToken, Task<OperationsQueueEvidence>> _loadQueue;
    private readonly Func<CancellationToken, Task<PrintJobRecoveryReport>> _loadRecovery;
    private readonly Func<DateTimeOffset> _clock;
    private int _requestedEpoch;
    private bool _isRefreshing;
    private DateTimeOffset? _refreshedAtUtc;
    private string _queueName = "未选择";
    private string _queueStateText = "未检查";
    private string _queueDetailText = "点击刷新以验证当前模板中保存的队列。";
    private string _queueObservedText = "尚无观测记录";
    private string _recoveryStateText = "未检查";
    private string _recoveryDetailText = "点击刷新以检查持久化打印作业凭据。";
    private string _diagnosticsText = "尚未加载诊断信息。";
    private string _sourceStatusText = "准备就绪，可刷新本地凭据。";
    private IReadOnlyList<PrintJobRecoveryCandidate> _candidates = Array.Empty<PrintJobRecoveryCandidate>();

    public OperationsOverviewViewModel(
        Func<CancellationToken, Task<OperationsQueueEvidence>> loadQueue,
        Func<CancellationToken, Task<PrintJobRecoveryReport>> loadRecovery,
        Func<DateTimeOffset>? clock = null)
    {
        _loadQueue = loadQueue ?? throw new ArgumentNullException(nameof(loadQueue));
        _loadRecovery = loadRecovery ?? throw new ArgumentNullException(nameof(loadRecovery));
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsRefreshing
    {
        get => _isRefreshing;
        private set
        {
            if (SetProperty(ref _isRefreshing, value))
            {
                OnPropertyChanged(nameof(CanRefresh));
                OnPropertyChanged(nameof(RefreshButtonText));
            }
        }
    }

    public bool CanRefresh => !IsRefreshing;

    public string RefreshButtonText => IsRefreshing ? "刷新中…" : "刷新";

    public DateTimeOffset? RefreshedAtUtc
    {
        get => _refreshedAtUtc;
        private set
        {
            if (SetProperty(ref _refreshedAtUtc, value))
            {
                OnPropertyChanged(nameof(RefreshedAtText));
            }
        }
    }

    public string RefreshedAtText => RefreshedAtUtc is null
        ? "尚未刷新"
        : $"刷新于 {RefreshedAtUtc.Value.ToLocalTime():yyyy-MM-dd HH:mm:ss}";

    public string QueueName { get => _queueName; private set => SetProperty(ref _queueName, value); }
    public string QueueStateText { get => _queueStateText; private set => SetProperty(ref _queueStateText, value); }
    public string QueueDetailText { get => _queueDetailText; private set => SetProperty(ref _queueDetailText, value); }
    public string QueueObservedText { get => _queueObservedText; private set => SetProperty(ref _queueObservedText, value); }
    public string RecoveryStateText { get => _recoveryStateText; private set => SetProperty(ref _recoveryStateText, value); }
    public string RecoveryDetailText { get => _recoveryDetailText; private set => SetProperty(ref _recoveryDetailText, value); }
    public string DiagnosticsText { get => _diagnosticsText; private set => SetProperty(ref _diagnosticsText, value); }
    public string SourceStatusText { get => _sourceStatusText; private set => SetProperty(ref _sourceStatusText, value); }
    public IReadOnlyList<PrintJobRecoveryCandidate> Candidates { get => _candidates; private set => SetProperty(ref _candidates, value); }

    public async Task<bool> RefreshAsync(CancellationToken cancellationToken = default)
    {
        var epoch = Interlocked.Increment(ref _requestedEpoch);
        IsRefreshing = true;
        SourceStatusText = "正在读取队列与恢复凭据…";

        try
        {
            var queueTask = ObserveAsync(_loadQueue, cancellationToken);
            var recoveryTask = ObserveAsync(_loadRecovery, cancellationToken);
            await Task.WhenAll(queueTask, recoveryTask).ConfigureAwait(true);

            if (epoch != Volatile.Read(ref _requestedEpoch))
            {
                return false;
            }

            var queue = await queueTask.ConfigureAwait(true);
            var recovery = await recoveryTask.ConfigureAwait(true);
            ApplyQueue(queue.Value, queue.Error);
            ApplyRecovery(recovery.Value, recovery.Error);
            RefreshedAtUtc = _clock();
            SourceStatusText = BuildSourceStatus(queue.Error, recovery.Error);
            return true;
        }
        finally
        {
            if (epoch == Volatile.Read(ref _requestedEpoch))
            {
                IsRefreshing = false;
            }
        }
    }

    private void ApplyQueue(OperationsQueueEvidence? evidence, Exception? error)
    {
        if (error is not null || evidence is null)
        {
            QueueName = "队列源不可用";
            QueueStateText = "读取失败";
            QueueDetailText = error?.Message ?? "未返回队列凭据。";
            QueueObservedText = "观测信息不可用";
            return;
        }

        QueueName = !string.IsNullOrWhiteSpace(evidence.CanonicalName)
            ? evidence.CanonicalName
            : !string.IsNullOrWhiteSpace(evidence.RequestedName)
                ? evidence.RequestedName
                : "未选择";
        QueueStateText = evidence.IsAvailable ? "可用" : "需要处理";
        QueueDetailText = evidence.IsAvailable
            ? "已精确解析保存的队列；未使用 Windows 默认打印机回退。"
            : string.IsNullOrWhiteSpace(evidence.ErrorMessage)
                ? "保存的队列不可用。请打开“打印机设置”选择已验证的队列。"
                : evidence.ErrorMessage;
        QueueObservedText = $"观测于 {evidence.ObservedAtUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss}";
    }

    private void ApplyRecovery(PrintJobRecoveryReport? report, Exception? error)
    {
        if (error is not null || report is null)
        {
            RecoveryStateText = "读取失败";
            RecoveryDetailText = error?.Message ?? "未返回恢复报告。";
            Candidates = Array.Empty<PrintJobRecoveryCandidate>();
            DiagnosticsText = "恢复诊断信息不可用。";
            return;
        }

        Candidates = report.Candidates;
        RecoveryStateText = report.RequiresRepair
            ? "需要修复事件日志"
            : report.HasPendingJobs
                ? $"{report.Candidates.Count} 个作业需要复核"
                : "正常";
        RecoveryDetailText = report.UserFacingSummary;
        DiagnosticsText = report.StoreDiagnostics.Count == 0
            ? "无持久化存储诊断信息。自动重试保持禁用状态。"
            : string.Join(Environment.NewLine, report.StoreDiagnostics.Select(item => $"• {item}"));
    }

    private static string BuildSourceStatus(Exception? queueError, Exception? recoveryError)
    {
        var failed = (queueError is not null ? 1 : 0) + (recoveryError is not null ? 1 : 0);
        return failed switch
        {
            0 => "本地凭据已是最新。",
            1 => "部分结果：有一个本地数据源未能读取。",
            _ => "无法刷新本地凭据。"
        };
    }

    private static async Task<(T? Value, Exception? Error)> ObserveAsync<T>(
        Func<CancellationToken, Task<T>> loader,
        CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            return (await loader(cancellationToken).ConfigureAwait(true), null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return (null, ex);
        }
    }

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
