using CommunityToolkit.Mvvm.ComponentModel;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>
/// Catálogo de textos da interface. A resolução é determinística: idioma atual,
/// inglês e, por fim, um marcador explícito de chave ausente.
/// </summary>
public sealed partial class LocalizationViewModel : ObservableObject
{
    public static LocalizationViewModel Current { get; } = new();

    public static IReadOnlyCollection<string> TranslationKeys { get; } =
        DesktopLocalizationCatalog.EffectiveKeys;

    [ObservableProperty]
    private string _language = ApplicationLanguages.DefaultCode;

    public string this[string key] => Resolve(key);

    public bool HasTranslation(string key) => LocalizationResolver.HasTranslation(DesktopLocalizationCatalog.Catalog, Language, key);

    public string LanguageLabel => this["language"];
    public string ThemeLabel => this["theme"];
    public string Connections => this["connections"];
    public string NewTab => this["newTab"];
    public string Open => this["open"];
    public string Save => this["save"];
    public string MoreActions => this["moreActions"];
    public string SaveAs => this["saveAs"];
    public string Preferences => this["preferences"];
    public string ThirdPartyLicenses => this["thirdPartyLicenses"];
    public string Databases => this["databases"];
    public string RefreshSelectedNode => this["refreshSelectedNode"];
    public string SearchLoadedItems => this["searchLoadedItems"];
    public string RefreshDatabases => this["refreshDatabases"];
    public string OpenManageConnections => this["openManageConnections"];
    public string NewScriptShortcut => this["newScriptShortcut"];
    public string OpenShortcut => this["openShortcut"];
    public string SaveShortcut => this["saveShortcut"];
    public string InterfaceLanguage => this["interfaceLanguage"];

    public string Resolve(string key) => LocalizationResolver.Resolve(DesktopLocalizationCatalog.Catalog, Language, key);

    public string ResolveOperationText(string source) => source switch
    {
        "Carregando conexões locais" => Resolve("operationLoadingProfiles"),
        "Carregando histórico do Console" => Resolve("operationLoadingConsoleHistory"),
        "Carregando topologia" => Resolve("operationLoadingTopology"),
        "Carregando índices" => Resolve("operationLoadingIndexes"),
        "Carregando detalhes da coleção" => Resolve("operationLoadingCollectionDetails"),
        "Salvando ambientes" => Resolve("operationSavingEnvironments"),
        "Salvando conexão" => Resolve("operationSavingConnection"),
        "Carregando histórico" => Resolve("operationLoadingHistory"),
        "Carregando histórico de arquivos" => Resolve("operationLoadingScriptHistory"),
        "Carregando consultas salvas" => Resolve("operationLoadingSavedQueries"),
        "Salvando consulta" => Resolve("operationSavingQuery"),
        "Excluindo consulta salva" => Resolve("operationDeletingSavedQuery"),
        "Carregando coleções" => Resolve("operationLoadingCollections"),
        "Carregando estado do servidor" => Resolve("operationLoadingServerStatus"),
        "Carregando estatísticas do banco" => Resolve("operationLoadingDatabaseStats"),
        "Carregando estatísticas da coleção" => Resolve("operationLoadingCollectionStats"),
        "Salvando documento" => Resolve("operationSavingDocument"),
        "Salvando arquivo" => Resolve("operationSavingFile"),
        " — concluído" => Resolve("operationCompletedSuffix"),
        " — cancelado" => Resolve("operationCancelledSuffix"),
        " — falha; consulte o diagnóstico da conexão" => Resolve("operationConnectionFailedSuffix"),
        " — falha; consulte os detalhes da operação" => Resolve("operationFailedSuffix"),
        _ when source.StartsWith("Carregando bancos — ", StringComparison.Ordinal)
            => Format("operationLoadingDatabases", source["Carregando bancos — ".Length..]),
        _ when source.StartsWith("Carregando página ", StringComparison.Ordinal)
            => Format("operationLoadingPage", source["Carregando página ".Length..]),
        _ => source
    };

    public string Format(string key, params object?[] arguments) =>
        string.Format(System.Globalization.CultureInfo.InvariantCulture, Resolve(key), arguments);

    partial void OnLanguageChanged(string value)
    {
        var normalized = ApplicationLanguages.Normalize(value);
        if (!string.Equals(value, normalized, StringComparison.Ordinal))
        {
            Language = normalized;
            return;
        }

        OnPropertyChanged("Item[]");
        foreach (var key in DesktopLocalizationCatalog.Catalog.Values.SelectMany(dictionary => dictionary.Keys).Distinct(StringComparer.Ordinal))
            OnPropertyChanged("Item[" + key + "]");
        OnPropertyChanged(nameof(LanguageLabel));
        OnPropertyChanged(nameof(ThemeLabel));
        OnPropertyChanged(nameof(Connections));
        OnPropertyChanged(nameof(NewTab));
        OnPropertyChanged(nameof(Open));
        OnPropertyChanged(nameof(Save));
        OnPropertyChanged(nameof(MoreActions));
        OnPropertyChanged(nameof(SaveAs));
        OnPropertyChanged(nameof(Preferences));
        OnPropertyChanged(nameof(Databases));
        OnPropertyChanged(nameof(RefreshSelectedNode));
        OnPropertyChanged(nameof(SearchLoadedItems));
        OnPropertyChanged(nameof(RefreshDatabases));
        OnPropertyChanged(nameof(OpenManageConnections));
        OnPropertyChanged(nameof(NewScriptShortcut));
        OnPropertyChanged(nameof(OpenShortcut));
        OnPropertyChanged(nameof(SaveShortcut));
        OnPropertyChanged(nameof(InterfaceLanguage));
    }
}
