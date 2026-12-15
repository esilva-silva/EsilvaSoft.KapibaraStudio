using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal static class LocalAgentModelSelection
{
    /// <summary>
    /// Plan of the DirectML profile for these preferences. A loaded agent package keeps the plan it was loaded with;
    /// otherwise the budget is evaluated again before loading. Without a coordinator or a profile, the agent is unprofiled.
    /// </summary>
    internal static async Task<LocalAgentProfilePlan> PlanAsync(LocalAgentProfileCoordinator? profiles, ILocalAiModelService models,
        AutocompleteSettings settings, CancellationToken cancellationToken)
    {
        if (profiles is null || !await profiles.IsProfileManagedAsync(settings, cancellationToken).ConfigureAwait(false))
            return LocalAgentProfilePlan.Unprofiled;
        if (profiles.CurrentFor(settings) is { IsProfiled: true, FolderName: { } folder } current && current.IsAvailable
            && models.LoadedModel is { } loaded && string.Equals(FolderOf(loaded.Path), folder, StringComparison.OrdinalIgnoreCase))
            return current;
        return await profiles.EvaluateAsync(settings, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Preferences with the agent folder replaced by the plan's profile package, when they differ.</summary>
    internal static AutocompleteSettings EffectiveSettings(AutocompleteSettings settings, LocalAgentProfilePlan plan) =>
        plan is { IsProfiled: true, FolderName: { } folder }
            ? settings with { ChatModel = folder, DewRoute = plan.Selection.DewRoute }
            : settings;

    private static string FolderOf(string path) => Path.GetFileName(Path.TrimEndingDirectorySeparator(path));
}
