using System.Windows;
using System.IO;
using ANLAbel.App.ViewModels;
using ANLAbel.Data.Automation;

namespace ANLAbel.App;

public partial class AutomationWindow : Window
{
    private readonly AutomationConsoleViewModel _viewModel;
    private readonly Action _history;
    private readonly Action _printCenter;
    private readonly Func<bool> _configure;
    private FileDropDetectionService? _runner;
    private readonly FileDropLifecycleStore _lifecycleStore;

    public AutomationWindow(Action history, Action printCenter, AutomationConsoleViewModel? viewModel = null, Func<bool>? configure = null)
    {
        InitializeComponent();
        _history = history;
        _printCenter = printCenter;
        _configure = configure ?? (() => new AutomationConfigurationWindow { Owner = this }.ShowDialog() == true);
        _lifecycleStore = new FileDropLifecycleStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ANLAbel", "automation-lifecycle.jsonl"));
        _viewModel = viewModel ?? new AutomationConsoleViewModel();
        DataContext = _viewModel;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e) => _viewModel.Refresh();
    private void Refresh_Click(object sender, RoutedEventArgs e) => _viewModel.Refresh();
    private void History_Click(object sender, RoutedEventArgs e) { _history(); Activate(); }
    private void PrintCenter_Click(object sender, RoutedEventArgs e) { _printCenter(); Activate(); }
    private void Configure_Click(object sender, RoutedEventArgs e) { if (_configure()) _viewModel.Refresh(); }
    private void Start_Click(object sender, RoutedEventArgs e)
    {
        if (_runner is { IsRunning: true }) { ReportLifecycle("运行中", "仅检测监听器处于活动状态；不会认领或调度打印。"); return; }
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ANLAbel");
        var configuration = new FileDropTriggerConfigurationStore(Path.Combine(root, "automation-trigger.json")).Read(out var diagnostic);
        if (configuration is null) { ReportLifecycle(diagnostic is null ? "已停止" : "错误", diagnostic is null ? "启动前请先配置本地触发器。" : $"配置需要修复: {diagnostic}"); return; }
        if (!TryRecordLifecycle("启动中", "已验证本地配置；正在启动仅检测监听器。")) return;
        _runner?.Dispose();
        _runner = new FileDropDetectionService(configuration.Configuration, new FileDropClaimLedger(Path.Combine(root, "automation-claims.jsonl")), message => Dispatcher.BeginInvoke(() => ReportLifecycle("错误", message)));
        if (_runner.TryStart(out var error)) ReportLifecycle("运行中", "仅检测监听器处于活动状态；不会认领或调度打印。");
        else { _runner.Dispose(); _runner = null; ReportLifecycle("错误", $"监听器未启动: {error}"); }
    }
    private void Stop_Click(object sender, RoutedEventArgs e) { _runner?.Dispose(); _runner = null; ReportLifecycle("已停止", "仅检测监听器未处于布防状态。"); }
    private void Claim_Click(object sender, RoutedEventArgs e)
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ANLAbel");
        var result = new FileDropClaimReviewService(new FileDropClaimLedger(Path.Combine(root, "automation-claims.jsonl"))).ClaimDetected(out var message);
        _viewModel.Refresh();
        ReportLifecycle(result > 0 ? "已认领" : "已停止", message);
    }
    private async void ValidateTemplate_Click(object sender, RoutedEventArgs e)
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ANLAbel");
        var configuration = new FileDropTriggerConfigurationStore(Path.Combine(root, "automation-trigger.json")).Read(out var diagnostic);
        if (configuration is null) { _viewModel.ReportLifecycle(diagnostic is null ? "无法验证模板策略：请先配置目标模板。" : $"模板策略配置需要修复: {diagnostic}"); return; }
        var result = await new AutomationTemplateBindingValidator().ValidateAsync(configuration.Configuration);
        _viewModel.ReportLifecycle(result.Allowed
            ? $"模板绑定有效: {result.Diagnostic} 未创建清单、队列或打印作业。"
            : $"模板绑定受阻: {result.Diagnostic}");
    }
    private void Close_Click(object sender, RoutedEventArgs e) { _runner?.Dispose(); _runner = null; TryRecordLifecycle("已停止", "控制台关闭，仅检测监听器已停止。"); Close(); }
    private bool TryRecordLifecycle(string state, string detail)
    {
        if (_lifecycleStore.TryAppend(state, detail, out _, out var error)) { _viewModel.ReportLifecycle($"{state} — {detail}"); return true; }
        _viewModel.ReportLifecycle($"错误 — 生命周期日志需要修复: {error}");
        return false;
    }
    private void ReportLifecycle(string state, string detail) => TryRecordLifecycle(state, detail);
}
