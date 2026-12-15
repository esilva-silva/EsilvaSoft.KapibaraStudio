using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed partial class AgentProductToolPermissionItem : ObservableObject
{
    private readonly Action<AgentProductToolPermissionItem, bool> _changed;
    private bool _suppressChanged;
    private string _displayName;
    public AgentProductToolPermissionItem(string name, string displayName, bool enabled, Action<AgentProductToolPermissionItem, bool> changed)
    { Name = name; _displayName = displayName; _isEnabled = enabled; _changed = changed; }
    public string Name { get; }
    public string DisplayName => _displayName;
    internal void SetDisplayName(string displayName) => SetProperty(ref _displayName, displayName, nameof(DisplayName));
    [ObservableProperty] private bool _isEnabled;
    partial void OnIsEnabledChanged(bool value) { if (!_suppressChanged) _changed(this, value); }
    internal void SetSelected(bool value)
    {
        if (IsEnabled == value) return;
        _suppressChanged = true;
        try { IsEnabled = value; }
        finally { _suppressChanged = false; }
    }
}
