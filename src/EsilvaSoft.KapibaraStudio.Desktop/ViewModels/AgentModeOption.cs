using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>
/// One operation mode offered in the composer. Label and hint only: what each mode allows comes exclusively from
/// <c>AgentModePolicy</c>, never from the UI.
/// </summary>
public sealed partial class AgentModeOption : ObservableObject
{
    private static LocalizationViewModel Text => LocalizationViewModel.Current;

    private readonly string _labelKey;
    private readonly string _hintKey;

    private AgentModeOption(AgentOperationMode mode, string labelKey, string hintKey)
    {
        Mode = mode;
        _labelKey = labelKey;
        _hintKey = hintKey;
        _label = Text.Resolve(labelKey);
        _hint = Text.Resolve(hintKey);
    }

    public AgentOperationMode Mode { get; }

    [ObservableProperty]
    private string _label;

    [ObservableProperty]
    private string _hint;

    internal void RefreshLocalizedText()
    {
        Label = Text.Resolve(_labelKey);
        Hint = Text.Resolve(_hintKey);
    }

    public static IReadOnlyList<AgentModeOption> All() =>
    [
        new(AgentOperationMode.Agent, "agentModeAgent", "agentModeAgentHint"),
        new(AgentOperationMode.Planning, "agentModePlanning", "agentModePlanningHint"),
        new(AgentOperationMode.Automatic, "agentModeAutomatic", "agentModeAutomaticHint"),
        new(AgentOperationMode.AskConfirmations, "agentModeAskConfirmations", "agentModeAskConfirmationsHint"),
    ];

    public override string ToString() => Label;
}
