using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using ANLAbel.Core.Models;

namespace ANLAbel.App.ViewModels;

/// <summary>CC-P7 read-only local-maintenance status. Mutation stays with its existing owners.</summary>
public sealed class LocalMaintenanceViewModel : INotifyPropertyChanged
{
    private readonly Func<IReadOnlyList<DataSource>> _sources;
    private readonly Func<string> _historyPath;
    private string _sourceStatus = "尚未刷新";
    private string _registryStatus = "尚未刷新";
    private string _preferencesStatus = "尚未刷新";
    private string _retentionStatus = "保留预览不可用：尚未配置已批准的保留、归档、备份或恢复策略。";

    public LocalMaintenanceViewModel(Func<IReadOnlyList<DataSource>> sources, Func<string> historyPath)
    {
        _sources = sources;
        _historyPath = historyPath;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public string SourceStatus { get => _sourceStatus; private set => Set(ref _sourceStatus, value); }
    public string RegistryStatus { get => _registryStatus; private set => Set(ref _registryStatus, value); }
    public string PreferencesStatus { get => _preferencesStatus; private set => Set(ref _preferencesStatus, value); }
    public string RetentionStatus { get => _retentionStatus; private set => Set(ref _retentionStatus, value); }

    public void Refresh()
    {
        try
        {
            var sources = _sources();
            var missing = sources.Count(source => string.IsNullOrWhiteSpace(source.FilePath) || !File.Exists(source.FilePath));
            RegistryStatus = sources.Count == 0
                ? "本地注册表可用；当前没有共享数据源。"
                : $"本地注册表: {sources.Count} 个数据源，{missing} 个文件缺失或不可用。";
            var history = _historyPath();
            SourceStatus = string.IsNullOrWhiteSpace(history)
                ? "历史凭据位置不可用。"
                : $"历史凭据位于本地: {Path.GetFileName(history)}。";
            var preferencesPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ANLAbel", "designer-preferences.json");
            PreferencesStatus = File.Exists(preferencesPath)
                ? "设计器首选项已保存在本地；请通过现有设计器控件进行修改。"
                : "尚无已保存的设计器首选项文件；当前使用应用程序默认设置。";
        }
        catch (Exception ex)
        {
            SourceStatus = $"读取维护状态失败: {ex.Message}";
            RegistryStatus = "数据源注册表状态不可用。";
            PreferencesStatus = "设计器首选项状态不可用。";
        }
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        return true;
    }
}
