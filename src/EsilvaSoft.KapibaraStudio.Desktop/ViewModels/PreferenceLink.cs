using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;


public sealed partial class PreferenceLink(PreferencesSection section, string label, string group, string? target, bool selected) : ObservableObject
{
    public PreferencesSection Section { get; } = section;
    public string Label { get; } = label;
    public string Group { get; } = group;
    public string? Target { get; } = target;
    public bool ShowGroup => Group.Length > 0;
    [ObservableProperty] private bool _selected = selected;
}
