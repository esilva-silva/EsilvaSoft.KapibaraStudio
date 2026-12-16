using CommunityToolkit.Mvvm.ComponentModel;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>One entry of the Permissions window navigation (same pattern as the Preferences categories).</summary>
public sealed partial class AgentPermissionsSectionItem : ObservableObject
{
    private static LocalizationViewModel Text => LocalizationViewModel.Current;

    public AgentPermissionsSectionItem(string key, string labelKey, string descriptionKey)
    {
        Key = key;
        LabelKey = labelKey;
        DescriptionKey = descriptionKey;
        _label = Text.Resolve(labelKey);
        _description = Text.Resolve(descriptionKey);
    }

    public string Key { get; }
    internal string LabelKey { get; }
    internal string DescriptionKey { get; }
    [ObservableProperty] private string _label;
    [ObservableProperty] private string _description;
    [ObservableProperty] private bool _isSelected;

    internal void Relocalize()
    {
        Label = Text.Resolve(LabelKey);
        Description = Text.Resolve(DescriptionKey);
    }
}
