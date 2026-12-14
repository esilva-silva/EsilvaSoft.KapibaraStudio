using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed partial class AgentChatViewModel
{
    private readonly AutocompleteSettingsViewModel? _localSettings;
    private LocalModelOption[] _packages = [];
    private sealed record PackageChoice(string Label, LocalModelOption Package, bool Automatic);
    private PackageChoice[] _choices = [];
    private string[] _labels = [];
    private string? _choice;
    private string? _modelError;
    private bool _changingPackage;
    internal Task PackageChange { get; private set; } = Task.CompletedTask;
    private bool _catalogReady;
    private bool _missingPackage;
    private int _discovery;

    private bool UsesLocalPicker => _localSettings is not null && SelectedProvider?.ProviderId == LocalAgentProvider.Id;
    private bool IsLocalChoiceReady => !UsesLocalPicker || (!_changingPackage && _catalogReady);
    public bool CanChangeModel => CanChangeProvider && (!UsesLocalPicker ||
        !_conversations.Values.Any(item => item.ProviderId == LocalAgentProvider.Id && item.IsBusy));

    // The provider's model ID remains independent of the localized label and the installation folder.
    public IEnumerable<string> ModelChoices => UsesLocalPicker ? _labels : Models;
    public string? ModelChoice
    {
        get => UsesLocalPicker ? _choice : SelectedModel;
        set
        {
            if (_updatingModelCatalog || value is null || value == ModelChoice) return;
            if (!UsesLocalPicker) { if (Models.Contains(value)) SelectedModel = value; return; }
            if (CanChangeModel && _choices.FirstOrDefault(choice => choice.Label == value) is { } choice)
                PackageChange = ChangePackageAsync(choice);
            else OnPropertyChanged(nameof(ModelChoice));
        }
    }

    public string? ModelCaption
    {
        get
        {
            if (!UsesLocalPicker || ModelChoice is not { } label) return ModelChoice;
            if (_missingPackage && !_changingPackage) return Text.Resolve("notFound");
            const string prefix = "KapiCoder-Mongo-Agent";
            if (!label.StartsWith(prefix, StringComparison.Ordinal)) return label;
            var family = label.Split(" — ", 2)[0];
            var variant = family[prefix.Length..].TrimStart('-');
            var name = variant switch { "" => "Agent", "B" => "Agent B", _ => variant };
            return name + (label.EndsWith("INT4", StringComparison.Ordinal) ? " INT4"
                : label.EndsWith("FP16", StringComparison.Ordinal) ? " FP16" : "");
        }
    }

    public string? ModelHint => UsesLocalPicker && _localSettings!.SavedSettings.AgentProfile.Length > 0
        ? ModelChoice + Environment.NewLine + _localSettings.AgentProfileWarning : ModelChoice;
    public string? ModelNotice => !UsesLocalPicker ? null : _modelError ??
        (_missingPackage ? ModelChoice : _localSettings!.SavedSettings.AgentProfile.Length > 0 ? Text.Resolve("agentFixedModel") : null);
    public bool HasModelNotice => !string.IsNullOrEmpty(ModelNotice);

    private void NotifyModelChoices()
    {
        OnPropertyChanged(nameof(ModelChoices));
        OnPropertyChanged(nameof(ModelChoice));
        OnPropertyChanged(nameof(ModelHint));
        OnPropertyChanged(nameof(ModelCaption));
        OnPropertyChanged(nameof(ModelNotice));
        OnPropertyChanged(nameof(HasModelNotice));
        OnPropertyChanged(nameof(CanChangeProvider));
        OnPropertyChanged(nameof(CanChangeModel));
        OnPropertyChanged(nameof(HasModels));
        SendCommand.NotifyCanExecuteChanged();
    }

    private void RebuildLocalChoices()
    {
        if (!UsesLocalPicker) return;
        var settings = _localSettings!.SavedSettings;
        var configured = settings.ModelReference(LocalModelRole.Chat);
        var selected = _packages.FirstOrDefault(item => string.Equals(item.Reference, configured,
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal));
        var choices = new List<PackageChoice>();
        var profiled = _packages.Where(item => AgentModelProfiles.ForInstalledPackage(item.Reference, item.Model?.Metadata) is not null).ToArray();
        var missing = selected is null && settings.ChatModel.Length > 0;
        var automatic = settings.AgentProfile.Length == 0 && selected is not null && profiled.Contains(selected);
        if (!missing && settings.AgentProfile.Length > 0 && selected?.Model?.Name != SelectedModel)
            selected = profiled.FirstOrDefault(item => item.Model?.Name == SelectedModel) ?? selected;
        if (profiled.Length > 0)
        {
            var label = Text.Resolve("agentProfileAutomatic");
            if (automatic && SelectedModel is not null) label += " · " + SelectedModel;
            choices.Add(new(label, automatic ? selected! : profiled[0], true));
        }
        foreach (var item in _packages)
        {
            var label = item.Title;
            if (_packages.Count(other => other.Title == label) > 1 || choices.Any(other => other.Label == label))
                label += " · " + item.Reference;
            choices.Add(new(label, item, false));
        }
        _choices = choices.ToArray();
        _choice = choices.FirstOrDefault(item => item.Automatic == automatic && item.Package == selected)?.Label;
        var labels = choices.Select(item => item.Label).ToList();
        if (_choice is null)
        {
            _choice = missing ? configured + " · " + Text.Resolve("notFound") : SelectedModel;
            if (_choice is not null && !labels.Contains(_choice)) labels.Insert(0, _choice);
        }
        _labels = labels.ToArray();
        _missingPackage = missing;
        _catalogReady = !missing;
        NotifyModelChoices();
    }

    public async Task RefreshLocalModelsAsync(bool checkForChanges = false)
    {
        if (_changingPackage) return;
        await ReadLocalModelsAsync(checkForChanges);
    }

    private async Task ReadLocalModelsAsync(bool checkForChanges)
    {
        if (!UsesLocalPicker || _disposed) return;
        if (!checkForChanges)
        {
            _catalogReady = false;
            SendCommand.NotifyCanExecuteChanged();
        }
        var version = ++_discovery;
        try
        {
            var packages = await _localSettings!.DiscoverAgentPackagesAsync(_lifetime.Token);
            if (version != _discovery || _disposed || !UsesLocalPicker) return;
            if (checkForChanges && _modelError is null && _catalogReady && packages.Select(p => (p.Reference, p.Title))
                .SequenceEqual(_packages.Select(p => (p.Reference, p.Title)))) return;
            await _services.Catalog!.RefreshProviderAsync(LocalAgentProvider.Id, _lifetime.Token);
            if (version != _discovery || _disposed || !UsesLocalPicker) return;
            _packages = packages;
            _modelError = null;
            ReloadProviders();
            if (UsesLocalPicker && SelectedProvider is { } local) RestoreReasoning(local);
            RebuildLocalChoices();
        }
        catch (Exception)
        {
            if (_disposed || version != _discovery || !UsesLocalPicker) return;
            _modelError = Text.Resolve("agentRefreshFailed");
            _catalogReady = false;
            NotifyModelChoices();
        }
    }

    private async Task ChangePackageAsync(PackageChoice choice)
    {
        _changingPackage = true;
        _choice = choice.Label;
        ++_discovery;
        NotifyModelChoices();
        try
        {
            await _localSettings!.SelectAgentPackageAsync(choice.Package, choice.Automatic, _lifetime.Token);
            _catalogReady = false;
            await ReadLocalModelsAsync(false);
            if (!_disposed && UsesLocalPicker) _host.OnPanelPreferencesChanged();
        }
        catch (Exception)
        {
            if (_disposed) return;
            _modelError = Text.Resolve("autocompleteNotSaved");
            // A synchronous failure can occur inside ComboBox's write to the binding.
            await Task.Yield();
            _choice = null;
            OnPropertyChanged(nameof(ModelChoice));
            RebuildLocalChoices();
        }
        finally
        {
            _changingPackage = false;
            NotifyModelChoices();
        }
    }
}
