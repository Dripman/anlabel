using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using ANLAbel.Core.Printing;
using ANLAbel.Data.PrintLogs;

namespace ANLAbel.App.ViewModels;

public sealed record HistorySnapshot(
    PrintJobRecoverySnapshot State,
    IReadOnlyList<PrintOperationLogEntry> Operations,
    IReadOnlyList<string> OperationDiagnostics,
    IReadOnlyList<PrintLogSummary> CsvEntries,
    IReadOnlyList<string> CsvDiagnostics);

public sealed class HistoryActivityRow
{
    public required string RecordId { get; init; }
    public required string RecordType { get; init; }
    public string TimestampText { get; init; } = "未知";
    public string TemplateOrQueue { get; init; } = "未知";
    public string Lifecycle { get; init; } = "未知";
    public string Evidence { get; init; } = "未知";
    public string Source { get; init; } = "未知";
    public string Detail { get; init; } = "暂无详细信息。";
}

/// <summary>Read-only P5 history projection with explicit source precedence and provenance.</summary>
public sealed class PrintHistoryViewModel : INotifyPropertyChanged
{
    private readonly Func<CancellationToken, Task<HistorySnapshot>> _load;
    private int _epoch;
    private bool _isRefreshing;
    private string _statusText = "准备就绪，可读取本地打印凭据。";
    private string _searchText = string.Empty;
    private string _detailText = "选择一条活动记录以查看溯源详情。";
    private readonly List<HistoryActivityRow> _all = [];
    private HistoryActivityRow? _selected;

    public PrintHistoryViewModel(Func<CancellationToken, Task<HistorySnapshot>> load) => _load = load ?? throw new ArgumentNullException(nameof(load));
    public event PropertyChangedEventHandler? PropertyChanged;
    public ObservableCollection<HistoryActivityRow> Rows { get; } = [];
    public bool IsRefreshing { get => _isRefreshing; private set { if (Set(ref _isRefreshing, value)) { OnChanged(nameof(CanRefresh)); OnChanged(nameof(RefreshButtonText)); } } }
    public bool CanRefresh => !IsRefreshing;
    public string RefreshButtonText => IsRefreshing ? "刷新中…" : "刷新";
    public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }
    public string SearchText { get => _searchText; set { if (Set(ref _searchText, value)) ApplyFilter(); } }
    public string DetailText { get => _detailText; private set => Set(ref _detailText, value); }
    public HistoryActivityRow? SelectedRow { get => _selected; set { if (Set(ref _selected, value)) DetailText = value?.Detail ?? "选择一条活动记录以查看溯源详情。"; } }

    public async Task<bool> RefreshAsync(CancellationToken token = default)
    {
        var epoch = Interlocked.Increment(ref _epoch); IsRefreshing = true; StatusText = "正在读取持久化状态、操作追踪与脱敏 CSV 摘要…";
        try
        {
            HistorySnapshot snapshot;
            try { snapshot = await _load(token).ConfigureAwait(true); }
            catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
            catch (Exception ex) { if (epoch == Volatile.Read(ref _epoch)) StatusText = $"历史记录刷新失败: {ex.Message}"; return false; }
            if (epoch != Volatile.Read(ref _epoch)) return false;
            BuildRows(snapshot); ApplyFilter();
            StatusText = BuildStatus(snapshot); return true;
        }
        finally { if (epoch == Volatile.Read(ref _epoch)) IsRefreshing = false; }
    }

    private void BuildRows(HistorySnapshot snapshot)
    {
        var selected = SelectedRow?.RecordId; _all.Clear();
        var operations = snapshot.Operations.Where(item => !string.IsNullOrWhiteSpace(item.JobId)).GroupBy(item => item.JobId, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.OrderByDescending(item => item.SpoolStatusObservedAtUtc ?? new DateTimeOffset(item.TimestampLocal)).First(), StringComparer.Ordinal);
        foreach (var state in snapshot.State.LatestEvents)
        {
            operations.TryGetValue(state.JobId, out var operation);
            _all.Add(FromState(state, operation));
        }
        foreach (var operation in snapshot.Operations.Where(item => !string.IsNullOrWhiteSpace(item.JobId) && !snapshot.State.LatestEvents.Any(state => state.JobId == item.JobId))) _all.Add(FromOperation(operation));
        foreach (var csv in snapshot.CsvEntries) _all.Add(new HistoryActivityRow { RecordId = $"csv:{csv.RecordNumber}", RecordType = "CSV标签记录", TimestampText = csv.PrintedAtLocal?.ToString("yyyy-MM-dd HH:mm:ss") + " 本地" ?? "未知本地时间", TemplateOrQueue = Join(csv.TemplateName, csv.PrinterName), Lifecycle = "非作业生命周期", Evidence = "仅标签明细摘要", Source = "CSV", Detail = $"CSV 标签记录 {csv.RecordNumber}；数量 {csv.Quantity}；未虚构 JobId。" });
        SelectedRow = _all.FirstOrDefault(row => row.RecordId == selected);
    }
    private static HistoryActivityRow FromState(PrintJobStateEvent state, PrintOperationLogEntry? operation) => new() { RecordId = state.JobId, RecordType = "打印作业", TimestampText = state.TimestampUtc.ToString("yyyy-MM-dd HH:mm:ss 'UTC'"), TemplateOrQueue = Join(operation?.TemplateName, state.PrinterName), Lifecycle = state.To.ToString(), Evidence = state.PhysicalOutputVerified ? "已记录校验器凭据" : string.IsNullOrWhiteSpace(state.QueueState) ? "持久化生命周期事件" : $"作业级假脱机: {state.QueueState}；物理出纸未验证", Source = operation is null ? "状态存储" : "状态存储 + 操作追踪", Detail = $"状态序号 {state.Sequence}；操作 {state.OperatorAction}；关联作业 {Blank(state.RelatedJobId)}；清单 {Blank(state.ManifestFingerprint)}；原因 {Blank(state.Reason)}。" };
    private static HistoryActivityRow FromOperation(PrintOperationLogEntry operation) => new() { RecordId = operation.JobId, RecordType = "作业追踪", TimestampText = (operation.SpoolStatusObservedAtUtc?.ToString("yyyy-MM-dd HH:mm:ss 'UTC'") ?? operation.TimestampLocal.ToString("yyyy-MM-dd HH:mm:ss '本地'")), TemplateOrQueue = Join(operation.TemplateName, operation.PrinterName), Lifecycle = "未知（无持久化状态事件）", Evidence = $"操作结果: {Blank(operation.Outcome)}；不替代生命周期", Source = "操作追踪", Detail = $"假脱机 {operation.SpoolJobId?.ToString() ?? "无"}: {Blank(operation.SpoolState)}。物理出纸未验证。{Blank(operation.OutcomeEvidence)}" };
    private void ApplyFilter() { var keep = SelectedRow?.RecordId; var query = SearchText.Trim(); Rows.Clear(); foreach (var row in _all.Where(row => string.IsNullOrWhiteSpace(query) || row.RecordId.Contains(query, StringComparison.OrdinalIgnoreCase) || row.TemplateOrQueue.Contains(query, StringComparison.OrdinalIgnoreCase) || row.Lifecycle.Contains(query, StringComparison.OrdinalIgnoreCase))) Rows.Add(row); SelectedRow = Rows.FirstOrDefault(row => row.RecordId == keep) ?? Rows.FirstOrDefault(); }
    private static string BuildStatus(HistorySnapshot snapshot) { var diagnostics = snapshot.State.StoreDiagnostics.Count + snapshot.OperationDiagnostics.Count + snapshot.CsvDiagnostics.Count; return diagnostics > 0 ? $"历史记录已加载，存在 {diagnostics} 条数据源诊断信息；有效凭据仍可见。" : $"历史记录已加载: {snapshot.State.LatestEvents.Count} 条作业状态记录，{snapshot.Operations.Count} 条操作追踪记录，{snapshot.CsvEntries.Count} 条 CSV 标签摘要记录。"; }
    private static string Join(string? first, string? second) => string.Join(" · ", new[] { first, second }.Where(value => !string.IsNullOrWhiteSpace(value)));
    private static string Blank(string? value) => string.IsNullOrWhiteSpace(value) ? "未知" : value;
    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null) { if (EqualityComparer<T>.Default.Equals(field, value)) return false; field = value; OnChanged(name); return true; }
    private void OnChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
