using System.ComponentModel;
using EsilvaSoft.KapibaraStudio.Application.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed partial class AutocompleteSettingsViewModel
{
    /// <summary>
    /// The agent may follow the autocomplete model only when that package also serves the agent role, by the same
    /// rule the provider applies (<see cref="LocalAgentProvider.CanServeAgent"/>). An unvalidated choice cannot be followed.
    /// </summary>
    public bool CanAgentFollowAutocomplete => SelectedModelOption?.Model is { } model && LocalAgentProvider.CanServeAgent(model);

    /// <summary>
    /// Explains a saved "follow the autocomplete model" choice whose package cannot serve the agent. The choice is kept
    /// as saved: the preferences never pick another model for the agent on their own.
    /// </summary>
    public string AgentModelWarning =>
        ChatEnabled && _chatModel.Length == 0 && SelectedModelOption?.Model is { } model && !LocalAgentProvider.CanServeAgent(model)
            ? F("autocompleteModelCannotServeAgent", model.Name) : "";

    public bool HasAgentModelWarning => AgentModelWarning.Length > 0;

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (e.PropertyName is nameof(ChatModel) or nameof(ChatEnabled) or nameof(SelectedModelOption)) RefreshAgentRole();
        if (e.PropertyName is nameof(ChatEnabled)) OnSelectedAgentProfileChanged(SelectedAgentProfile);
    }

    /// <summary>Re-evaluates the follow option; also called when the selected package finishes validating in place.</summary>
    private void RefreshAgentRole()
    {
        OnPropertyChanged(nameof(CanAgentFollowAutocomplete));
        OnPropertyChanged(nameof(AgentModelWarning));
        OnPropertyChanged(nameof(HasAgentModelWarning));
        UseAutocompleteModelForAgentCommand.NotifyCanExecuteChanged();
    }
}
