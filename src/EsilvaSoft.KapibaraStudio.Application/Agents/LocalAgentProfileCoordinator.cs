using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>The agent profile and package a turn will use, or why the DirectML agent is unavailable.</summary>
public sealed record LocalAgentProfilePlan(AgentProfileSelection Selection, string? FolderName)
{
    /// <summary>
    /// False when neither the agent model nor the preferences name a DirectML agent profile (a custom or development
    /// package): the agent then keeps the package's own limits, exactly as before the profiles existed.
    /// </summary>
    public bool IsProfiled { get; init; } = true;

    public AgentModelProfile? Profile => Selection.Profile;
    public bool IsAvailable => !IsProfiled || Selection.IsAvailable;

    public static LocalAgentProfilePlan Unprofiled { get; } = new(new AgentProfileSelection(), null) { IsProfiled = false };
}

/// <summary>
/// Gathers what <see cref="AgentProfileSelector"/> needs (installed profile packages, the DirectML budget from DXGI and
/// the available memory) and remembers fallbacks after failures until the preferences change. Evaluation happens before
/// the agent model is loaded; a loaded model keeps its plan. It never loads a model, opens a network connection or
/// changes the saved device preference.
/// </summary>
public sealed class LocalAgentProfileCoordinator(ILocalAiModelService models, IGpuMemoryBudgetProbe? gpu = null, ISystemMemoryProbe? memory = null)
{
    private readonly object _lock = new();
    private AgentProfileSelection? _fallback;
    private AutocompleteSettings? _fallbackFor;
    private LocalAgentProfilePlan? _current;
    private AutocompleteSettings? _currentFor;

    /// <summary>Last plan evaluated; null before the first evaluation.</summary>
    public LocalAgentProfilePlan? Current
    {
        get { lock (_lock) return _current; }
    }

    /// <summary>The last plan, when it was evaluated for exactly these preferences.</summary>
    public LocalAgentProfilePlan? CurrentFor(AutocompleteSettings settings)
    {
        lock (_lock) return _currentFor == settings ? _current : null;
    }

    public event EventHandler? PlanChanged;

    /// <summary>
    /// Whether these preferences put the local agent under a DirectML profile, by name alone: a known profile id or the
    /// download folder of a profile. <see cref="IsProfileManagedAsync"/> also reads the agent package's metadata.
    /// </summary>
    public static bool IsProfileManaged(AutocompleteSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return AgentModelProfiles.FindById(settings.AgentProfile) is not null
            || AgentModelProfiles.FindByInstallFolder(settings.ModelReference(LocalModelRole.Chat)) is not null;
    }

    /// <summary>
    /// <see cref="IsProfileManaged"/>, or the agent package declares a known profile in its <c>profile</c> block. Reading
    /// the metadata never loads the model; an unreadable package is simply not profiled.
    /// </summary>
    public async Task<bool> IsProfileManagedAsync(AutocompleteSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (IsProfileManaged(settings)) return true;
        if (!settings.HasModelSelection(LocalModelRole.Chat)) return false;
        try
        {
            var validation = await models.ValidateModelAsync(settings.ResolveModelPath(LocalModelRole.Chat, models.DefaultDirectory), cancellationToken)
                .ConfigureAwait(false);
            return validation.Validity == LocalModelValidity.Valid && AgentModelProfiles.FindForPackage(validation.Model?.Metadata?.AgentProfile) is not null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException) { return false; }
    }

    public async Task<LocalAgentProfilePlan> EvaluateAsync(AutocompleteSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);
        if (!await IsProfileManagedAsync(settings, cancellationToken).ConfigureAwait(false)) return Publish(LocalAgentProfilePlan.Unprofiled, settings);
        AgentProfileSelection? fallback;
        lock (_lock)
        {
            if (_fallbackFor is not null && _fallbackFor != settings) { _fallback = null; _fallbackFor = null; }
            fallback = _fallback;
        }
        if (fallback is not null) return Publish(new(fallback, fallback.Profile?.FolderName), settings);
        var (installed, budget, ram) = await GatherAsync(settings, cancellationToken).ConfigureAwait(false);
        var selection = AgentProfileSelector.Select(installed, budget, ram, settings.AgentProfile);
        if (installed.FirstOrDefault(p => p.IsDew12) is { } dew &&
            (selection.Profile?.IsDew12 == true || !selection.IsAvailable && settings.AgentProfile is "" or "nano"))
            selection = AgentProfileSelector.SelectDew(dew, await DevicesAsync(settings, cancellationToken).ConfigureAwait(false), ram, settings.DewDevice);
        return Publish(new(selection, selection.Profile?.FolderName), settings);
    }

    /// <summary>
    /// Records that <paramref name="failed"/> could not load or generate and returns the next step of the chain (smaller
    /// context, lower profile, or unavailable). The fallback lasts until the preferences change.
    /// </summary>
    public Task<LocalAgentProfilePlan> ReportFailureAsync(LocalAgentProfilePlan failed, AutocompleteSettings settings,
        CancellationToken cancellationToken = default) => ReportFailureAsync(failed, settings, false, cancellationToken);

    public async Task<LocalAgentProfilePlan> ReportFailureAsync(LocalAgentProfilePlan failed, AutocompleteSettings settings,
        bool overflow, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(failed);
        ArgumentNullException.ThrowIfNull(settings);
        if (!failed.IsProfiled || failed.Profile is null) return failed;
        var (installed, budget, ram) = await GatherAsync(settings, cancellationToken).ConfigureAwait(false);
        var next = failed.Selection.DewRoute is not null
            ? AgentProfileSelector.SelectDew(failed.Profile, await DevicesAsync(settings, cancellationToken).ConfigureAwait(false),
                ram, settings.DewDevice, failed.Selection, overflow)
            : AgentProfileSelector.NextAfterFailure(failed.Selection, installed, budget, ram);
        if (next.Profile is { IsDew12: true } dew && next.DewRoute is null)
            next = AgentProfileSelector.SelectDew(dew, await DevicesAsync(settings, cancellationToken).ConfigureAwait(false), ram, settings.DewDevice);
        if (overflow && !next.IsAvailable) return failed;
        // Dew retries within the turn. Re-evaluate live memory after an unload or a transient device failure.
        lock (_lock)
        {
            _fallback = failed.Selection.DewRoute is null ? next : null;
            _fallbackFor = settings;
        }
        return Publish(new(next, next.Profile?.FolderName), settings);
    }

    private Task<IReadOnlyList<GpuMemoryBudget>> DevicesAsync(AutocompleteSettings settings, CancellationToken token) =>
        gpu is null || settings.DewDevice == "cpu" ? Task.FromResult<IReadOnlyList<GpuMemoryBudget>>([]) : gpu.QueryAllAsync(token);

    private LocalAgentProfilePlan Publish(LocalAgentProfilePlan plan, AutocompleteSettings settings)
    {
        bool changed;
        lock (_lock)
        {
            changed = _current != plan;
            _current = plan;
            _currentFor = settings;
        }
        if (changed) PlanChanged?.Invoke(this, EventArgs.Empty);
        return plan;
    }

    private async Task<(IReadOnlyCollection<AgentModelProfile> Installed, GpuBudgetResult Budget, long? Ram)> GatherAsync(AutocompleteSettings settings,
        CancellationToken cancellationToken)
    {
        var installed = await InstalledProfilesAsync(settings, cancellationToken).ConfigureAwait(false);
        var cpuOnly = settings.AgentProfile == "nano" && settings.DewDevice == "cpu" && installed.Any(p => p.IsDew12);
        var budget = gpu is null || cpuOnly
            ? GpuBudgetResult.Unavailable(GpuBudgetUnavailableReason.NoDirectMlDevice)
            : await gpu.QueryAsync(cancellationToken).ConfigureAwait(false);
        return (installed, budget, memory?.GetAvailablePhysicalBytes());
    }

    /// <summary>
    /// Valid agent packages in the models directory that serve a profile, by their metadata <c>profile</c> block or by
    /// their download folder, each with the limits its package declares. One package per profile: the configured agent folder
    /// wins, then the download folder, then the first folder by name.
    /// </summary>
    private async Task<IReadOnlyCollection<AgentModelProfile>> InstalledProfilesAsync(AutocompleteSettings settings, CancellationToken cancellationToken)
    {
        var validations = await models.DiscoverModelsAsync(settings.ModelDirectory, cancellationToken).ConfigureAwait(false);
        var configured = settings.ModelReference(LocalModelRole.Chat);
        var candidates = new List<AgentModelProfile>();
        foreach (var validation in validations)
        {
            if (validation.Validity != LocalModelValidity.Valid || validation.Model is not { } model || !LocalAgentProvider.CanServeAgent(model)) continue;
            var folder = Path.GetFileName(Path.TrimEndingDirectorySeparator(model.Path));
            if (AgentModelProfiles.ForInstalledPackage(folder, model.Metadata) is { } profile) candidates.Add(profile);
        }
        return candidates.GroupBy(profile => profile.Id, StringComparer.Ordinal)
            .Select(group => group.OrderBy(profile => string.Equals(profile.FolderName, configured,
                    OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) ? 0
                    : profile.PackageFolder is null ? 1 : 2)
                .ThenBy(profile => profile.FolderName, StringComparer.OrdinalIgnoreCase).First())
            .ToArray();
    }
}
