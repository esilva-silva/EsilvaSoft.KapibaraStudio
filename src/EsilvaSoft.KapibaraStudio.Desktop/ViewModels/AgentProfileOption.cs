using CommunityToolkit.Mvvm.ComponentModel;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>One entry of the agent profile choice: automatic (empty id) or a fixed DirectML profile.</summary>
public sealed partial class AgentProfileOption(string id, AgentModelProfile? profile) : ObservableObject
{
    public KapiModel? Identity => Profile is null ? null : KapiCatalog.Find(Profile.Repository);
    public string Id { get; } = id;
    public AgentModelProfile? Profile { get; } = profile;
    [ObservableProperty] private string _label = "";
    [ObservableProperty] private string _detail = "";
    public override string ToString() => Label;
}
