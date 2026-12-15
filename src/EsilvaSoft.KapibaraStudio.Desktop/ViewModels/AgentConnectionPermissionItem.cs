using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed partial class AgentConnectionPermissionItem : ObservableObject
{
    private readonly Action<AgentConnectionPermissionItem, bool> _changed;
    private bool _suppressChanged;
    public AgentConnectionPermissionItem(Guid id, string name, bool isSelected, Action<AgentConnectionPermissionItem, bool> changed)
    { Id = id; Name = name; _isSelected = isSelected; _changed = changed; }
    public Guid Id { get; }
    public string Name { get; }
    [ObservableProperty] private bool _isSelected;
    partial void OnIsSelectedChanged(bool value) { if (!_suppressChanged) _changed(this, value); }
    internal void SetSelected(bool value)
    {
        if (IsSelected == value) return;
        _suppressChanged = true;
        try { IsSelected = value; }
        finally { _suppressChanged = false; }
    }
}
