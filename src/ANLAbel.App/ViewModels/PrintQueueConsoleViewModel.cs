using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using ANLAbel.Printing.PrinterProfiles;

namespace ANLAbel.App.ViewModels;

public sealed record SavedQueueEvidence(
    string RequestedName,
    bool IsAvailable,
    string CanonicalName,
    string ErrorMessage,
    DateTimeOffset ObservedAtUtc);

public sealed class PrintQueueRow
{
    public required string QueueName { get; init; }
    public string DriverName { get; init; } = "未知";
    public bool IsDefault { get; init; }
    public bool IsDiscovered { get; init; }
    public string SavedRelation { get; init; } = "其他已发现队列";
    public string Availability { get; init; } = "未知";
    public string Detail { get; init; } = "已发现队列不代表队列健康状态。";
    public DateTimeOffset ObservedAtUtc { get; init; }
}

/// <summary>
/// Read-only P2 projection. It makes source errors explicit and never turns a
/// default marker, discovered queue, or job observation into a selection or a
/// command capability.
/// </summary>
public sealed class PrintQueueConsoleViewModel : INotifyPropertyChanged
{
    private readonly Func<CancellationToken, Task<PrinterDiscoveryResult>> _discover;
    private readonly Func<CancellationToken, Task<SavedQueueEvidence>> _loadSavedQueue;
    private readonly Func<DateTimeOffset> _clock;
    private readonly List<PrintQueueRow> _allRows = [];
    private int _epoch;
    private bool _isRefreshing;
    private string _searchText = string.Empty;
    private string _filter = "全部";
    private string _statusText = "准备就绪，可读取本地队列凭据。";
    private string _detailText = "选择一个队列以仅查看本地可用的凭据。";
    private DateTimeOffset? _refreshedAtUtc;
    private PrintQueueRow? _selectedRow;

    public PrintQueueConsoleViewModel(
        Func<CancellationToken, Task<PrinterDiscoveryResult>> discover,
        Func<CancellationToken, Task<SavedQueueEvidence>> loadSavedQueue,
        Func<DateTimeOffset>? clock = null)
    {
        _discover = discover ?? throw new ArgumentNullException(nameof(discover));
        _loadSavedQueue = loadSavedQueue ?? throw new ArgumentNullException(nameof(loadSavedQueue));
        _clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public ObservableCollection<PrintQueueRow> Rows { get; } = [];
    public IReadOnlyList<string> Filters { get; } = ["全部", "已保存", "不可用", "未知"];
    public bool IsRefreshing { get => _isRefreshing; private set { if (Set(ref _isRefreshing, value)) { OnChanged(nameof(CanRefresh)); OnChanged(nameof(RefreshButtonText)); } } }
    public bool CanRefresh => !IsRefreshing;
    public string RefreshButtonText => IsRefreshing ? "刷新中…" : "刷新";
    public string StatusText { get => _statusText; private set => Set(ref _statusText, value); }
    public string DetailText { get => _detailText; private set => Set(ref _detailText, value); }
    public DateTimeOffset? RefreshedAtUtc { get => _refreshedAtUtc; private set { if (Set(ref _refreshedAtUtc, value)) OnChanged(nameof(RefreshedAtText)); } }
    public string RefreshedAtText => RefreshedAtUtc is null ? "尚未刷新" : $"刷新于 {RefreshedAtUtc.Value.ToLocalTime():yyyy-MM-dd HH:mm:ss}";
    public string SearchText { get => _searchText; set { if (Set(ref _searchText, value)) ApplyFilter(); } }
    public string Filter { get => _filter; set { if (Set(ref _filter, value)) ApplyFilter(); } }
    public PrintQueueRow? SelectedRow { get => _selectedRow; set { if (Set(ref _selectedRow, value)) DetailText = value is null ? "选择一个队列以仅查看本地可用的凭据。" : value.Detail; } }

    public async Task<bool> RefreshAsync(CancellationToken cancellationToken = default)
    {
        var epoch = Interlocked.Increment(ref _epoch);
        IsRefreshing = true;
        StatusText = "正在读取本地与连接队列以及已保存队列凭据…";
        try
        {
            var discoveryTask = ObserveAsync(_discover, cancellationToken);
            var savedTask = ObserveAsync(_loadSavedQueue, cancellationToken);
            await Task.WhenAll(discoveryTask, savedTask).ConfigureAwait(true);
            if (epoch != Volatile.Read(ref _epoch)) return false;

            var discovery = await discoveryTask.ConfigureAwait(true);
            var saved = await savedTask.ConfigureAwait(true);
            BuildRows(discovery.Value, discovery.Error, saved.Value, saved.Error);
            RefreshedAtUtc = _clock();
            StatusText = BuildStatus(discovery.Value, discovery.Error, saved.Error);
            ApplyFilter();
            return true;
        }
        finally
        {
            if (epoch == Volatile.Read(ref _epoch)) IsRefreshing = false;
        }
    }

    private void BuildRows(PrinterDiscoveryResult? discovery, Exception? discoveryError, SavedQueueEvidence? saved, Exception? savedError)
    {
        var selectedName = SelectedRow?.QueueName;
        _allRows.Clear();
        var observedAt = _clock();
        if (discoveryError is null && discovery is not null)
        {
            foreach (var printer in discovery.Printers)
            {
                _allRows.Add(CreateRow(printer, saved, savedError, observedAt));
            }
        }

        var savedName = saved?.RequestedName;
        var hasSavedRow = !string.IsNullOrWhiteSpace(savedName) && _allRows.Any(row => string.Equals(row.QueueName, savedName, StringComparison.OrdinalIgnoreCase));
        if (!hasSavedRow && !string.IsNullOrWhiteSpace(savedName))
        {
            _allRows.Add(new PrintQueueRow
            {
                QueueName = savedName,
                IsDiscovered = false,
                SavedRelation = savedError is null && saved?.IsAvailable == true ? "已保存且可用" : "已保存但不可用",
                Availability = savedError is null && saved?.IsAvailable == true ? "可用" : "不可用",
                Detail = savedError?.Message ?? saved?.ErrorMessage ?? "当前队列发现结果中未包含已保存的队列。",
                ObservedAtUtc = saved?.ObservedAtUtc ?? observedAt
            });
        }

        if (discoveryError is not null)
        {
            _allRows.Add(new PrintQueueRow { QueueName = "队列发现源", IsDiscovered = false, SavedRelation = "未知", Availability = "枚举失败", Detail = discoveryError.Message, ObservedAtUtc = observedAt });
        }
        else if (discovery is { IsSuccess: false })
        {
            _allRows.Add(new PrintQueueRow { QueueName = "队列发现源", IsDiscovered = false, SavedRelation = "未知", Availability = "枚举失败", Detail = discovery.ErrorMessage, ObservedAtUtc = observedAt });
        }

        SelectedRow = _allRows.FirstOrDefault(row => string.Equals(row.QueueName, selectedName, StringComparison.OrdinalIgnoreCase));
    }

    private static PrintQueueRow CreateRow(PrinterInfo printer, SavedQueueEvidence? saved, Exception? savedError, DateTimeOffset observedAt)
    {
        var matchesSaved = !string.IsNullOrWhiteSpace(saved?.RequestedName) && string.Equals(printer.Name, saved.RequestedName, StringComparison.OrdinalIgnoreCase);
        var available = matchesSaved && savedError is null && saved?.IsAvailable == true;
        var unavailable = matchesSaved && (!available);
        return new PrintQueueRow
        {
            QueueName = printer.Name,
            DriverName = string.IsNullOrWhiteSpace(printer.DriverName) ? "未知" : printer.DriverName,
            IsDefault = printer.IsDefault,
            IsDiscovered = true,
            SavedRelation = string.IsNullOrWhiteSpace(saved?.RequestedName) ? "未选择" : matchesSaved ? available ? "已保存且可用" : "已保存但不可用" : "其他已发现队列",
            Availability = available ? "可用" : unavailable ? "不可用" : "未知",
            Detail = available ? "已精确解析显式保存的队列；默认标记仅供参考。" : unavailable ? savedError?.Message ?? saved?.ErrorMessage ?? "已保存的队列不可用。" : "仅为已发现的队列；不代表队列健康状态或作业观测。",
            ObservedAtUtc = matchesSaved ? saved?.ObservedAtUtc ?? observedAt : observedAt
        };
    }

    private void ApplyFilter()
    {
        var prior = SelectedRow?.QueueName;
        var query = SearchText.Trim();
        var filtered = _allRows.Where(row =>
            (string.IsNullOrWhiteSpace(query) || row.QueueName.Contains(query, StringComparison.OrdinalIgnoreCase) || row.DriverName.Contains(query, StringComparison.OrdinalIgnoreCase)) &&
            (Filter == "全部" || Filter == "已保存" && row.SavedRelation.StartsWith("已保存", StringComparison.Ordinal) || Filter == "不可用" && row.Availability is "不可用" or "枚举失败" || Filter == "未知" && row.Availability == "未知"))
            .ToArray();
        Rows.Clear();
        foreach (var row in filtered) Rows.Add(row);
        SelectedRow = Rows.FirstOrDefault(row => string.Equals(row.QueueName, prior, StringComparison.OrdinalIgnoreCase)) ?? Rows.FirstOrDefault();
    }

    private static string BuildStatus(PrinterDiscoveryResult? discovery, Exception? discoveryError, Exception? savedError) =>
        discoveryError is not null || discovery is { IsSuccess: false }
            ? "打印机枚举失败；已保存队列的凭据保持独立。"
            : savedError is not null ? "队列发现已完成；无法读取已保存队列的查询结果。"
            : discovery is null || discovery.Printers.Count == 0 ? "未发现本地或网络连接的队列。"
            : $"已发现 {discovery.Printers.Count} 个队列；默认标记仅供参考。";

    private static async Task<(T? Value, Exception? Error)> ObserveAsync<T>(Func<CancellationToken, Task<T>> loader, CancellationToken token) where T : class
    {
        try { return (await loader(token).ConfigureAwait(true), null); }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (Exception ex) { return (null, ex); }
    }
    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null) { if (EqualityComparer<T>.Default.Equals(field, value)) return false; field = value; OnChanged(name); return true; }
    private void OnChanged([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
