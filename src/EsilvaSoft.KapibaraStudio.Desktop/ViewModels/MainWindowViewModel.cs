using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject
{
    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);
    private static string F(string key, params object?[] arguments) => LocalizationViewModel.Current.Format(key, arguments);
    private readonly WorkspaceService _workspace;

    private readonly HashSet<string> _knownFields = new(StringComparer.Ordinal);

    private readonly WorkspaceToolOperation _operation;
    private readonly WorkspaceDocumentTools _documentTools;
    private readonly WorkspaceAuditTools _auditTools;
    private readonly WorkspaceQueryTools _queryTools;
    private readonly WorkspaceProfileEditor _profileEditor;
    private readonly WorkspaceIndexDiagnostics _indexDiagnostics;
    private readonly WorkspaceServerDiagnostics _serverDiagnostics;
    private readonly WorkspaceCollectionPreviews _collectionPreviews;

    private readonly bool _autoLoadCollections;

    public MainWindowViewModel(WorkspaceService workspace, bool autoLoadCollections = true)
    {
        workspace.OperationLocalizer = LocalizationViewModel.Current.ResolveOperationText;
        _workspace = workspace;
        _operation = new WorkspaceToolOperation(
            value => IsOperationRunning = value, value => StatusMessage = value, value => FooterMessage = value, SetError);
        _documentTools = new WorkspaceDocumentTools(workspace);
        _auditTools = new WorkspaceAuditTools(workspace);
        _queryTools = new WorkspaceQueryTools(workspace);
        _profileEditor = new WorkspaceProfileEditor(workspace);
        _indexDiagnostics = new WorkspaceIndexDiagnostics(workspace);
        _serverDiagnostics = new WorkspaceServerDiagnostics(workspace);
        _collectionPreviews = new WorkspaceCollectionPreviews(workspace);
        _autoLoadCollections = autoLoadCollections;
        ExportResults = T("exportDatabaseInitial");
        ExportProgress = string.Empty;
        ImportResults = T("importDatabaseInitial");
        IndexResults = T("indexesInitial");
        AutocompleteSuggestions = T("autocompleteFieldsNote");
        LoadProfilesCommand.Execute(null);
        _ = LoadProfilerCaptureRecoveryAsync();
    }

    public ObservableCollection<string> Databases { get; } = [];

    public ObservableCollection<string> Collections { get; } = [];

    [ObservableProperty] private string _exportProgress = string.Empty;
    [ObservableProperty] private double _exportProgressValue;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanExportDatabase))]
    [NotifyCanExecuteChangedFor(nameof(ExportDatabaseCommand))]
    private bool _isExportInProgress;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelectedProfile))]
    [NotifyPropertyChangedFor(nameof(HasNoSelectedProfile))]
    [NotifyPropertyChangedFor(nameof(CollectionContextHint))]
    [NotifyPropertyChangedFor(nameof(SelectedProfileDetails))]
    [NotifyPropertyChangedFor(nameof(CanExportDatabase))]
    [NotifyPropertyChangedFor(nameof(CanCreateDatabase))]
    [NotifyPropertyChangedFor(nameof(CanDropDatabase))]
    [NotifyPropertyChangedFor(nameof(CanLoadDatabaseStats))]
    [NotifyPropertyChangedFor(nameof(CanLoadCollectionStats))]
    [NotifyPropertyChangedFor(nameof(CanImportDatabase))]
    [NotifyPropertyChangedFor(nameof(CanCreateCollection))]
    [NotifyPropertyChangedFor(nameof(CanRenameCollection))]
    [NotifyPropertyChangedFor(nameof(CanDropCollection))]
    [NotifyPropertyChangedFor(nameof(CanConfigureCollectionValidation))]
    [NotifyPropertyChangedFor(nameof(CanUpdateView))]
    [NotifyCanExecuteChangedFor(nameof(DeleteSelectedProfileCommand))]
    [NotifyCanExecuteChangedFor(nameof(EditSelectedProfileCommand))]
    [NotifyCanExecuteChangedFor(nameof(DuplicateSelectedProfileCommand))]
    [NotifyCanExecuteChangedFor(nameof(TestSelectedConnectionCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadDatabasesCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExecuteQueryCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadCollectionValidationCommand))]
    [NotifyCanExecuteChangedFor(nameof(SampleSchemaFieldsCommand))]
    [NotifyCanExecuteChangedFor(nameof(InferCollectionValidatorCommand))]
    [NotifyCanExecuteChangedFor(nameof(CountExactDocumentsCommand))]
    [NotifyCanExecuteChangedFor(nameof(CountEstimatedDocumentsCommand))]
    [NotifyCanExecuteChangedFor(nameof(GetDistinctValuesCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveSavedQueryCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExplainQueryCommand))]
    [NotifyCanExecuteChangedFor(nameof(InsertDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(PreviewDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(InsertManyDocumentsCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReplaceDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(UpdateDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadIndexesCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadIndexDiagnosticsCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateIndexCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportDatabaseCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateDatabaseCommand))]
    [NotifyCanExecuteChangedFor(nameof(DropDatabaseCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadServerStatusCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadTopologyCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadCurrentOperationsCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadDatabaseStatsCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadCollectionStatsCommand))]
    [NotifyCanExecuteChangedFor(nameof(DropIndexCommand))]
    [NotifyCanExecuteChangedFor(nameof(ImportDatabaseCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateCollectionCommand))]
    [NotifyCanExecuteChangedFor(nameof(RenameCollectionCommand))]
    [NotifyCanExecuteChangedFor(nameof(DropCollectionCommand))]
    [NotifyCanExecuteChangedFor(nameof(ConfigureCollectionValidationCommand))]
    [NotifyCanExecuteChangedFor(nameof(UpdateViewCommand))]
    private ConnectionProfile? _selectedProfile;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanExportDatabase))]
    [NotifyPropertyChangedFor(nameof(CanDropDatabase))]
    [NotifyPropertyChangedFor(nameof(CanLoadDatabaseStats))]
    [NotifyPropertyChangedFor(nameof(CanLoadCollectionStats))]
    [NotifyPropertyChangedFor(nameof(CanImportDatabase))]
    [NotifyPropertyChangedFor(nameof(CanCreateCollection))]
    [NotifyPropertyChangedFor(nameof(CanRenameCollection))]
    [NotifyPropertyChangedFor(nameof(CanDropCollection))]
    [NotifyPropertyChangedFor(nameof(CanConfigureCollectionValidation))]
    [NotifyPropertyChangedFor(nameof(CanUpdateView))]
    [NotifyCanExecuteChangedFor(nameof(ExecuteQueryCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadCollectionValidationCommand))]
    [NotifyCanExecuteChangedFor(nameof(SampleSchemaFieldsCommand))]
    [NotifyCanExecuteChangedFor(nameof(InferCollectionValidatorCommand))]
    [NotifyCanExecuteChangedFor(nameof(CountExactDocumentsCommand))]
    [NotifyCanExecuteChangedFor(nameof(CountEstimatedDocumentsCommand))]
    [NotifyCanExecuteChangedFor(nameof(GetDistinctValuesCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveSavedQueryCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExplainQueryCommand))]
    [NotifyCanExecuteChangedFor(nameof(InsertDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(PreviewDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(InsertManyDocumentsCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReplaceDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(UpdateDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadIndexesCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadIndexDiagnosticsCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateIndexCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportDatabaseCommand))]
    [NotifyCanExecuteChangedFor(nameof(DropDatabaseCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadDatabaseStatsCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadCollectionStatsCommand))]
    [NotifyCanExecuteChangedFor(nameof(DropIndexCommand))]
    [NotifyCanExecuteChangedFor(nameof(ImportDatabaseCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateCollectionCommand))]
    [NotifyCanExecuteChangedFor(nameof(RenameCollectionCommand))]
    [NotifyCanExecuteChangedFor(nameof(DropCollectionCommand))]
    [NotifyCanExecuteChangedFor(nameof(ConfigureCollectionValidationCommand))]
    [NotifyCanExecuteChangedFor(nameof(UpdateViewCommand))]
    [NotifyPropertyChangedFor(nameof(CollectionContextHint))]
    private string? _selectedDatabase;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExecuteQueryCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadCollectionValidationCommand))]
    [NotifyCanExecuteChangedFor(nameof(SampleSchemaFieldsCommand))]
    [NotifyCanExecuteChangedFor(nameof(InferCollectionValidatorCommand))]
    [NotifyCanExecuteChangedFor(nameof(CountExactDocumentsCommand))]
    [NotifyCanExecuteChangedFor(nameof(CountEstimatedDocumentsCommand))]
    [NotifyCanExecuteChangedFor(nameof(GetDistinctValuesCommand))]
    [NotifyCanExecuteChangedFor(nameof(SaveSavedQueryCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExplainQueryCommand))]
    [NotifyCanExecuteChangedFor(nameof(InsertDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(PreviewDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(InsertManyDocumentsCommand))]
    [NotifyCanExecuteChangedFor(nameof(ReplaceDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(UpdateDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(DeleteDocumentCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadIndexesCommand))]
    [NotifyCanExecuteChangedFor(nameof(LoadIndexDiagnosticsCommand))]
    [NotifyCanExecuteChangedFor(nameof(CreateIndexCommand))]
    [NotifyPropertyChangedFor(nameof(CanLoadCollectionStats))]
    [NotifyCanExecuteChangedFor(nameof(LoadCollectionStatsCommand))]
    [NotifyPropertyChangedFor(nameof(CanDropIndex))]
    [NotifyCanExecuteChangedFor(nameof(DropIndexCommand))]
    [NotifyCanExecuteChangedFor(nameof(RenameCollectionCommand))]
    [NotifyCanExecuteChangedFor(nameof(DropCollectionCommand))]
    [NotifyPropertyChangedFor(nameof(CanConfigureCollectionValidation))]
    [NotifyCanExecuteChangedFor(nameof(ConfigureCollectionValidationCommand))]
    [NotifyPropertyChangedFor(nameof(CanUpdateView))]
    [NotifyCanExecuteChangedFor(nameof(UpdateViewCommand))]
    [NotifyPropertyChangedFor(nameof(CollectionContextHint))]
    private string? _selectedCollection;

    [ObservableProperty]
    private string _statusMessage = T("readyPeriod");

    [ObservableProperty]
    private string _footerMessage = T("localWorkspaceFooter");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCancelOperation))]
    [NotifyCanExecuteChangedFor(nameof(CancelOperationCommand))]
    private bool _isOperationRunning;

    public bool HasSelectedProfile => SelectedProfile is not null;

    public bool HasNoSelectedProfile => SelectedProfile is null;

    public string CollectionContextHint => SelectedProfile is null
        ? T("selectConnectionToStart")
        : string.IsNullOrWhiteSpace(SelectedDatabase)
            ? T("clickLoadDatabases")
            : string.IsNullOrWhiteSpace(SelectedCollection)
                ? T("chooseCollectionQuery")
                : F("readyContext", SelectedDatabase, SelectedCollection);

    public bool CanExecuteQuery => SelectedProfile is not null && !string.IsNullOrWhiteSpace(SelectedDatabase) && !string.IsNullOrWhiteSpace(SelectedCollection);

    public bool CanCancelOperation => IsOperationRunning;

    [RelayCommand(CanExecute = nameof(CanCancelOperation))]
    private void CancelOperation() => _operation.Cancel();

    public string SelectedProfileDetails => SelectedProfile is null
        ? T("noConnectionSelected")
        : string.Join(" · ",
            F("folderValue", SelectedProfile.Folder ?? T("noFolder")),
            F("defaultDatabaseValue", SelectedProfile.DefaultDatabase ?? T("notDefined")),
            SelectedProfile.Environment ?? T("noEnvironment"),
            F("lastConnectionValue", SelectedProfile.LastConnectedAt?.ToLocalTime().ToString("g", CultureInfo.CurrentCulture) ?? T("never")));

    partial void OnSelectedProfileChanged(ConnectionProfile? value)
    {
        NotifyImportTargetChanged();
        NotifyStandaloneImportTargetChanged();
        Databases.Clear();
        Collections.Clear();
        _knownFields.Clear();
        QueryHistory.Clear();
        SavedQueries.Clear();
        SelectedSavedQuery = null;
        SelectedDatabase = value?.DefaultDatabase;
        SelectedCollection = null;
        if (QueryHistoryEnabled)
        {
            _ = LoadQueryHistoryAsync();
        }

        _ = LoadSavedQueriesAsync();
    }

    partial void OnSelectedDatabaseChanged(string? value)
    {
        NotifyImportTargetChanged();
        NotifyStandaloneImportTargetChanged();
        Collections.Clear();
        SelectedCollection = null;
        ExecuteQueryCommand.NotifyCanExecuteChanged();
        ExportDatabaseCommand.NotifyCanExecuteChanged();

        if (_autoLoadCollections && SelectedProfile is not null && !string.IsNullOrWhiteSpace(value))
        {
            _ = LoadCollectionsAsync(value);
        }
    }

    partial void OnSelectedCollectionChanged(string? value)
    {
        // Selecting a profile or database also clears the collection. A return to the same name
        // must not restore an earlier preview or a confirmation that was still in flight.
        _mutationTargetRevision++;
        DocumentPreview = T("documentPreviewInitial");
        IndexVisibilityConfirmation = string.Empty;
        _knownFields.Clear();
        QuerySuggestions.Clear();
        SelectedQuerySuggestion = null;
        AutocompleteSuggestions = T("autocompleteFieldsNote");
    }

    [RelayCommand(CanExecute = nameof(HasSelectedProfile))]
    private async Task LoadDatabasesAsync()
    {
        if (SelectedProfile is null)
        {
            return;
        }

        await RunAsync(async cancellationToken =>
        {
            var databases = await _workspace.GetDatabasesAsync(SelectedProfile, cancellationToken);
            Databases.Clear();

            foreach (var database in databases)
            {
                Databases.Add(database);
            }

            SelectedDatabase ??= Databases.FirstOrDefault();
            StatusMessage = F("databasesLoaded", Databases.Count);
        });
    }

    private async Task RecordAuditAsync(string action, ConnectionProfile? profile, string? database, string? collection, string summary)
    {
        try
        {
            await _auditTools.RecordAsync(action, profile, database, collection, summary);
        }
        catch (Exception exception)
        {
            StatusMessage = F("auditNotRecorded", exception.Message);
        }
    }

    private async Task LoadCollectionsAsync(string database)
    {
        if (SelectedProfile is null)
        {
            return;
        }

        await RunAsync(async cancellationToken =>
        {
            var collections = await _workspace.GetCollectionsAsync(SelectedProfile, database, cancellationToken);
            Collections.Clear();

            foreach (var collection in collections)
            {
                Collections.Add(collection);
            }

            StatusMessage = F("collectionsLoaded", Collections.Count, database);
        });
    }

    private bool TryGetCollectionContext(out ConnectionProfile profile, out string database, out string collection)
    {
        profile = SelectedProfile!;
        database = SelectedDatabase!;
        collection = SelectedCollection!;
        return profile is not null && !string.IsNullOrWhiteSpace(database) && !string.IsNullOrWhiteSpace(collection);
    }

    private Task<bool> RunAsync(Func<CancellationToken, Task> operation) => _operation.RunAsync(operation);

    private void SetError(string message)
    {
        StatusMessage = F("errorPrefix", message);
        FooterMessage = T("operationNotCompleted");
    }

    #region Audit

    public ObservableCollection<AuditEntry> AuditEntries { get; } = [];

    [ObservableProperty]
    private string _auditExportPath = string.Empty;

    [RelayCommand]
    private async Task LoadAuditAsync()
    {
        await RunAsync(async cancellationToken =>
        {
            var entries = await _auditTools.LoadAsync(cancellationToken);
            AuditEntries.Clear();
            foreach (var entry in entries)
            {
                AuditEntries.Add(entry);
            }

            AdministrationResults = entries.Count == 0
                ? T("auditInitialNone")
                : string.Join(Environment.NewLine, entries.Select(entry => entry.DisplayText));
            StatusMessage = F("auditLoaded", entries.Count);
        });
    }

    [RelayCommand]
    private async Task ExportAuditAsync()
    {
        if (string.IsNullOrWhiteSpace(AuditExportPath))
        {
            SetError(T("auditPathRequired"));
            return;
        }

        if (!string.Equals(Path.GetExtension(AuditExportPath), ".json", StringComparison.OrdinalIgnoreCase))
        {
            SetError(T("auditExtension"));
            return;
        }

        try
        {
            await _auditTools.ExportAsync(AuditExportPath);
            StatusMessage = F("auditExported", AuditExportPath);
        }
        catch (TextExportFileAlreadyExistsException)
        {
            SetError(T("auditAlreadyExists"));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException)
        {
            SetError(F("auditExportFailed", exception.Message));
        }
    }

    #endregion

    #region CollectionAdmin

    public IReadOnlyList<CollectionValidationLevel> CollectionValidationLevels { get; } = Enum.GetValues<CollectionValidationLevel>();

    public IReadOnlyList<CollectionValidationAction> CollectionValidationActions { get; } = Enum.GetValues<CollectionValidationAction>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCreateCollection))]
    [NotifyCanExecuteChangedFor(nameof(CreateCollectionCommand))]
    private string _newCollectionName = string.Empty;

    [ObservableProperty]
    private bool _newCollectionIsCapped;

    [ObservableProperty]
    private bool _newCollectionIsView;

    [ObservableProperty]
    private bool _newCollectionIsClustered;

    [ObservableProperty]
    private string _newCollectionClusteredIndexKey = "{ \"_id\": 1 }";

    [ObservableProperty]
    private string _newCollectionViewOn = string.Empty;

    [ObservableProperty]
    private string _newCollectionViewPipeline = "[]";

    [ObservableProperty]
    private string _newCollectionCollation = string.Empty;

    [ObservableProperty]
    private decimal? _newCollectionMaxSizeBytes;

    [ObservableProperty]
    private decimal? _newCollectionMaxDocuments;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRenameCollection))]
    [NotifyCanExecuteChangedFor(nameof(RenameCollectionCommand))]
    private string _renameCollectionName = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRenameCollection))]
    [NotifyCanExecuteChangedFor(nameof(RenameCollectionCommand))]
    private bool _renameDropTarget;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRenameCollection))]
    [NotifyCanExecuteChangedFor(nameof(RenameCollectionCommand))]
    private string _renameDropTargetConfirmation = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanDropCollection))]
    [NotifyCanExecuteChangedFor(nameof(DropCollectionCommand))]
    private string _dropCollectionConfirmation = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanUpdateView))]
    [NotifyCanExecuteChangedFor(nameof(UpdateViewCommand))]
    private string _viewUpdateConfirmation = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanUpdateView))]
    [NotifyCanExecuteChangedFor(nameof(UpdateViewCommand))]
    private string _viewUpdatePipeline = "[]";

    [ObservableProperty]
    private string _viewUpdateSourceCollection = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanConfigureCollectionValidation))]
    [NotifyCanExecuteChangedFor(nameof(ConfigureCollectionValidationCommand))]
    private string _collectionValidatorJson = "{\n  \"$jsonSchema\": {\n    \"bsonType\": \"object\"\n  }\n}";

    [ObservableProperty]
    private CollectionValidationLevel _collectionValidationLevel = CollectionValidationLevel.Strict;

    [ObservableProperty]
    private CollectionValidationAction _collectionValidationAction = CollectionValidationAction.Error;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanConfigureCollectionValidation))]
    [NotifyCanExecuteChangedFor(nameof(ConfigureCollectionValidationCommand))]
    private string _collectionValidationConfirmation = string.Empty;

    [ObservableProperty]
    private string _collectionValidationReadbackText = string.Empty;

    public bool CanLoadCollectionStats => CanExecuteQuery;

    public bool CanCreateCollection => SelectedProfile is { IsReadOnly: false }
        && !string.IsNullOrWhiteSpace(SelectedDatabase)
        && !string.IsNullOrWhiteSpace(NewCollectionName);

    public bool CanRenameCollection => SelectedProfile is { IsReadOnly: false }
        && CanExecuteQuery
        && !string.IsNullOrWhiteSpace(RenameCollectionName)
        && (!RenameDropTarget || (string.Equals(RenameCollectionName, RenameDropTargetConfirmation.Trim(), StringComparison.Ordinal)
            && HasCurrentRenameTargetPreview()));

    public bool CanDropCollection => SelectedProfile is { IsReadOnly: false }
        && CanExecuteQuery && string.Equals(SelectedCollection, DropCollectionConfirmation.Trim(), StringComparison.Ordinal);

    public bool CanConfigureCollectionValidation => SelectedProfile is { IsReadOnly: false }
        && CanExecuteQuery
        && !string.IsNullOrWhiteSpace(CollectionValidatorJson)
        && string.Equals(SelectedCollection, CollectionValidationConfirmation.Trim(), StringComparison.Ordinal);

    public bool CanUpdateView => SelectedProfile is { IsReadOnly: false }
        && CanExecuteQuery
        && !string.IsNullOrWhiteSpace(ViewUpdatePipeline)
        && string.Equals(SelectedCollection, ViewUpdateConfirmation.Trim(), StringComparison.Ordinal);

    [RelayCommand(CanExecute = nameof(CanCreateCollection))]
    private async Task CreateCollectionAsync()
    {
        var profile = SelectedProfile;
        var database = SelectedDatabase;
        if (profile is null || string.IsNullOrWhiteSpace(database))
        {
            return;
        }

        var name = NewCollectionName;
        var isView = NewCollectionIsView;
        var originalCollection = SelectedCollection;
        var request = new CollectionCreateRequest(
            database,
            name,
            NewCollectionIsCapped,
            NewCollectionMaxSizeBytes is null ? null : decimal.ToInt64(NewCollectionMaxSizeBytes.Value),
            NewCollectionMaxDocuments is null ? null : decimal.ToInt64(NewCollectionMaxDocuments.Value),
            NewCollectionIsView ? NewCollectionViewOn : null,
            NewCollectionIsView ? NewCollectionViewPipeline : null,
            string.IsNullOrWhiteSpace(NewCollectionCollation) ? null : NewCollectionCollation,
            NewCollectionIsClustered,
            NewCollectionIsClustered ? NewCollectionClusteredIndexKey : null);
        if (!await RunAsync(cancellationToken => _workspace.CreateCollectionAsync(profile, request, cancellationToken)))
        {
            return;
        }

        NewCollectionName = string.Empty;
        NewCollectionIsCapped = false;
        NewCollectionIsView = false;
        NewCollectionIsClustered = false;
        NewCollectionClusteredIndexKey = "{ \"_id\": 1 }";
        NewCollectionViewOn = string.Empty;
        NewCollectionViewPipeline = "[]";
        NewCollectionCollation = string.Empty;
        NewCollectionMaxSizeBytes = null;
        NewCollectionMaxDocuments = null;
        StatusMessage = isView ? F("viewCreated", name) : F("collectionCreated", name);
        await RecordAuditAsync(
            isView ? "view.create" : "collection.create",
            profile,
            database,
            name,
            isView ? T("viewCreatedAudit") : T("collectionCreatedAudit"));
        await ReloadCollectionsForOriginalContextAsync(profile, database, originalCollection, name);
    }

    [RelayCommand(CanExecute = nameof(CanRenameCollection))]
    private async Task RenameCollectionAsync()
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var sourceCollection))
        {
            return;
        }

        var targetCollection = RenameCollectionName;
        var request = new CollectionRenameRequest(database, sourceCollection, targetCollection, RenameDropTarget, RenameDropTargetConfirmation);
        var preview = _renameTargetPreview;
        if (request.DropTarget && !HasCurrentRenameTargetPreview())
        {
            SetError(T("renameTargetPreviewRequired"));
            return;
        }

        if (!await RunAsync(async cancellationToken =>
            {
                if (request.DropTarget)
                {
                    var currentDefinition = await _workspace.GetCollectionDefinitionAsync(profile, database, targetCollection, cancellationToken);
                    if (!preview!.MatchesObservedDefinition(currentDefinition))
                    {
                        throw new InvalidOperationException(T("renameTargetPreviewChanged"));
                    }
                }

                await _workspace.RenameCollectionAsync(profile, request, cancellationToken);
            }))
        {
            return;
        }

        _renameTargetPreview = null;
        RenameTargetPreviewText = string.Empty;
        RenameCollectionName = string.Empty;
        RenameDropTarget = false;
        RenameDropTargetConfirmation = string.Empty;
        StatusMessage = F("collectionRenamed", sourceCollection, targetCollection);
        await RecordAuditAsync("collection.rename", profile, database, targetCollection, F("collectionRenamedAudit", sourceCollection, targetCollection));
        await ReloadCollectionsForOriginalContextAsync(profile, database, sourceCollection, targetCollection);
    }

    [RelayCommand(CanExecute = nameof(CanUpdateView))]
    private async Task UpdateViewAsync()
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var view))
        {
            return;
        }

        var request = new ViewUpdateRequest(
            database,
            view,
            ViewUpdatePipeline,
            ViewUpdateConfirmation,
            string.IsNullOrWhiteSpace(ViewUpdateSourceCollection) ? null : ViewUpdateSourceCollection);
        if (!await RunAsync(cancellationToken => _workspace.UpdateViewAsync(
            profile,
            request,
            cancellationToken)))
        {
            return;
        }

        ViewUpdateConfirmation = string.Empty;
        StatusMessage = F("viewPipelineUpdated", view);
        await RecordAuditAsync("view.update", profile, database, view, T("viewPipelineUpdatedAudit"));
    }

    [RelayCommand(CanExecute = nameof(CanConfigureCollectionValidation))]
    private async Task ConfigureCollectionValidationAsync()
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var collection))
        {
            return;
        }

        var level = CollectionValidationLevel;
        var action = CollectionValidationAction;
        var request = new CollectionValidationRequest(
            database,
            collection,
            CollectionValidatorJson,
            level,
            action,
            CollectionValidationConfirmation);
        if (!await RunAsync(cancellationToken => _workspace.ConfigureCollectionValidationAsync(
            profile,
            request,
            cancellationToken)))
        {
            return;
        }

        CollectionValidationConfirmation = string.Empty;
        CollectionValidationInfo? observed = null;
        var readbackSucceeded = await RunAsync(async cancellationToken =>
            observed = await _workspace.GetCollectionValidationAsync(profile, database, collection, cancellationToken));
        if (IsOriginalCollectionContext(profile, database, collection))
        {
            var matches = readbackSucceeded && CollectionValidationReadback.Matches(request, observed!);
            CollectionValidationReadbackText = readbackSucceeded
                ? (matches
                    ? T("validationReadbackMatches")
                    : T("validationReadbackDiffers"))
                    + Environment.NewLine + F("validationObservedOptions", observed!.ValidationLevel, observed.ValidationAction)
                    + Environment.NewLine + observed.ValidatorJson
                : T("validationReadbackFailed");
            StatusMessage = readbackSucceeded
                ? (matches
                    ? F("collectionValidationUpdated", collection)
                    : T("validationReadbackDiffers"))
                : T("validationReadbackFailed");
        }

        await RecordAuditAsync(
            "collection.validation.configure",
            profile,
            database,
            collection,
            F("validationConfiguredAudit", level, action));
    }

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private async Task LoadCollectionValidationAsync()
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var collection))
        {
            return;
        }

        CollectionValidationInfo? validation = null;
        if (!await RunAsync(async cancellationToken =>
        {
            validation = await _workspace.GetCollectionValidationAsync(profile, database, collection, cancellationToken);
        }))
        {
            return;
        }

        if (IsOriginalCollectionContext(profile, database, collection))
        {
            CollectionValidatorJson = validation!.ValidatorJson;
            CollectionValidationLevel = validation.ValidationLevel;
            CollectionValidationAction = validation.ValidationAction;
            StatusMessage = F("collectionValidationLoaded", collection);
        }
    }

    [RelayCommand(CanExecute = nameof(CanDropCollection))]
    private async Task DropCollectionAsync()
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var collection))
        {
            return;
        }

        if (!await RunAsync(cancellationToken => _workspace.DropCollectionAsync(
            profile,
            new CollectionDropRequest(database, collection, DropCollectionConfirmation),
            cancellationToken)))
        {
            return;
        }

        DropCollectionConfirmation = string.Empty;
        StatusMessage = F("collectionRemoved", collection);
        await RecordAuditAsync("collection.drop", profile, database, collection, T("collectionRemovedAudit"));
        await ReloadCollectionsForOriginalContextAsync(profile, database, collection);
    }

    [RelayCommand(CanExecute = nameof(CanLoadCollectionStats))]
    private async Task LoadCollectionStatsAsync()
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var collection))
        {
            return;
        }

        await RunAsync(async cancellationToken =>
        {
            AdministrationResults = await _workspace.GetCollectionStatsAsync(profile, database, collection, cancellationToken);
            StatusMessage = F("collectionStatsLoaded", collection);
        });
    }

    private bool IsOriginalCollectionContext(ConnectionProfile profile, string database, string? collection = null) =>
        ReferenceEquals(SelectedProfile, profile)
        && string.Equals(SelectedDatabase, database, StringComparison.Ordinal)
        && (collection is null || string.Equals(SelectedCollection, collection, StringComparison.Ordinal));

    private async Task ReloadCollectionsForOriginalContextAsync(
        ConnectionProfile profile,
        string database,
        string? originalCollection,
        string? selectCollection = null)
    {
        IReadOnlyList<string>? collections = null;
        if (!await RunAsync(async cancellationToken =>
            collections = await _workspace.GetCollectionsAsync(profile, database, cancellationToken)))
        {
            return;
        }

        if (!IsOriginalCollectionContext(profile, database)
            || !string.Equals(SelectedCollection, originalCollection, StringComparison.Ordinal))
        {
            return;
        }

        Collections.Clear();
        foreach (var collection in collections!)
        {
            Collections.Add(collection);
        }

        SelectedCollection = selectCollection is null
            ? null
            : Collections.FirstOrDefault(collection => string.Equals(collection, selectCollection, StringComparison.Ordinal));
    }

    #endregion

    #region CollectionMaintenance

    private CollectionMaintenancePlan? _collectionMaintenancePlan;

    [ObservableProperty]
    private string _collectionMaintenancePreviewText = string.Empty;

    public bool CanApplyCollectionValidationPlan => HasCurrentCollectionMaintenancePlan(CollectionMaintenanceKind.ConfigureValidation)
        && SelectedProfile is { IsReadOnly: false }
        && string.Equals(SelectedCollection, CollectionValidationConfirmation.Trim(), StringComparison.Ordinal);

    [RelayCommand]
    private Task PreviewCollectionValidationAsync() => PreviewCollectionMaintenanceAsync(CollectionMaintenanceKind.ConfigureValidation);

    [RelayCommand(CanExecute = nameof(CanApplyCollectionValidationPlan))]
    private Task ApplyCollectionValidationPlanAsync() => ApplyCollectionMaintenanceAsync(CollectionMaintenanceKind.ConfigureValidation);

    private async Task PreviewCollectionMaintenanceAsync(CollectionMaintenanceKind kind)
    {
        var profile = SelectedProfile;
        var database = SelectedDatabase;
        var collection = SelectedCollection;
        if (profile is null || string.IsNullOrWhiteSpace(database) || string.IsNullOrWhiteSpace(collection))
            return;

        ClearCollectionMaintenancePlan();
        var signature = CollectionMaintenanceSignature(profile, database, collection, kind);
        CollectionMaintenancePreflight? state = null;
        if (!await RunAsync(async cancellationToken =>
            {
                state = await _collectionPreviews.ReadMaintenanceAsync(profile, database, collection, cancellationToken);
                if (!IsOriginalCollectionContext(profile, database, collection)
                    || !ReferenceEquals(profile, SelectedProfile)
                    || !string.Equals(signature, CurrentCollectionMaintenanceSignature(kind), StringComparison.Ordinal))
                    return;

                _collectionMaintenancePlan = new CollectionMaintenancePlan(
                    profile, database, collection, kind, signature, state, DateTimeOffset.UtcNow);
                CollectionMaintenancePreviewText = WorkspaceCollectionPreviews.FormatMaintenancePreview(
                    _collectionMaintenancePlan, CollectionValidatorJson, CollectionValidationLevel, CollectionValidationAction);
                NotifyCollectionMaintenanceCommands();
            }))
        {
            ClearCollectionMaintenancePlan();
            return;
        }
    }

    private async Task ApplyCollectionMaintenanceAsync(CollectionMaintenanceKind kind)
    {
        var plan = _collectionMaintenancePlan;
        var explicitlyConfirmed = IsCollectionMaintenanceConfirmed(kind);
        if (plan is null || !explicitlyConfirmed || !HasCurrentCollectionMaintenancePlan(kind)
            || !IsOriginalCollectionContext(plan.Profile, plan.Database, plan.Collection))
            return;

        var commandAttempted = false;
        var staleState = false;
        var succeeded = await RunAsync(async cancellationToken =>
        {
            var current = await _collectionPreviews.ReadMaintenanceAsync(plan.Profile, plan.Database, plan.Collection, cancellationToken);
            if (!IsOriginalCollectionContext(plan.Profile, plan.Database, plan.Collection)
                || !HasCurrentCollectionMaintenancePlan(kind)
                || !IsCollectionMaintenanceConfirmed(kind))
                throw new InvalidOperationException(T("collectionMaintenancePlanStale"));
            if (!plan.State.MatchesObservedState(current))
            {
                staleState = true;
                throw new InvalidOperationException(T("collectionMaintenancePlanStale"));
            }

            string commandResult;
            switch (kind)
            {
                case CollectionMaintenanceKind.ConfigureValidation:
                    commandAttempted = true;
                    var validationRequest = new CollectionValidationRequest(
                        plan.Database,
                        plan.Collection,
                        CollectionValidatorJson,
                        CollectionValidationLevel,
                        CollectionValidationAction,
                        CollectionValidationConfirmation,
                        plan.State);
                    await _workspace.ConfigureCollectionValidationAsync(plan.Profile, validationRequest, cancellationToken);
                    commandResult = T("collectionMaintenanceCollModAccepted");
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(kind));
            }

            var after = await _collectionPreviews.ReadMaintenanceAsync(plan.Profile, plan.Database, plan.Collection, cancellationToken);
            if (kind == CollectionMaintenanceKind.ConfigureValidation
                && !CollectionValidationReadback.Matches(
                    new CollectionValidationRequest(plan.Database, plan.Collection, CollectionValidatorJson,
                        CollectionValidationLevel, CollectionValidationAction, CollectionValidationConfirmation, plan.State),
                    after.Validation))
                throw new InvalidOperationException(T("collectionMaintenanceReadbackDiffers"));

            if (IsOriginalCollectionContext(plan.Profile, plan.Database, plan.Collection))
            {
                CollectionMaintenancePreviewText = WorkspaceCollectionPreviews.FormatMaintenanceResult(
                    plan, after, commandResult);
                AdministrationResults = commandResult;
                StatusMessage = T("collectionMaintenanceVerified");
            }
        });

        if (!succeeded && commandAttempted)
        {
            if (IsOriginalCollectionContext(plan.Profile, plan.Database, plan.Collection))
            {
                CollectionMaintenancePreviewText += Environment.NewLine + T("collectionMaintenanceEffectUncertain");
                StatusMessage = T("collectionMaintenanceEffectUncertain");
            }
            _collectionMaintenancePlan = null;
            NotifyCollectionMaintenanceCommands();
        }
        else if (!succeeded && staleState)
        {
            _collectionMaintenancePlan = null;
            CollectionMaintenancePreviewText = T("collectionMaintenancePlanStale");
            NotifyCollectionMaintenanceCommands();
        }
        if (succeeded)
        {
            await RecordAuditAsync(
                "collection.validation.configure",
                plan.Profile,
                plan.Database,
                plan.Collection,
                T("collectionMaintenanceAudit"));
            CollectionValidationConfirmation = string.Empty;
            NotifyCollectionMaintenanceCommands();
            _collectionMaintenancePlan = null;
        }
    }

    private bool HasCurrentCollectionMaintenancePlan(CollectionMaintenanceKind kind) =>
        _collectionMaintenancePlan is { } plan
        && plan.Kind == kind
        && ReferenceEquals(plan.Profile, SelectedProfile)
        && string.Equals(plan.Signature, CurrentCollectionMaintenanceSignature(kind), StringComparison.Ordinal);

    private bool IsCollectionMaintenanceConfirmed(CollectionMaintenanceKind kind) => CanApplyCollectionValidationPlan;

    private string CurrentCollectionMaintenanceSignature(CollectionMaintenanceKind kind) =>
        CollectionMaintenanceSignature(SelectedProfile, SelectedDatabase, SelectedCollection, kind);

    private string CollectionMaintenanceSignature(ConnectionProfile? profile, string? database, string? collection, CollectionMaintenanceKind kind) =>
        string.Join("\u001f",
            profile?.Id.ToString("D") ?? string.Empty,
            profile?.SourceGenerationId?.ToString("D") ?? string.Empty,
            database ?? string.Empty,
            collection ?? string.Empty,
            kind,
            kind == CollectionMaintenanceKind.ConfigureValidation ? CollectionValidatorJson : string.Empty,
            kind == CollectionMaintenanceKind.ConfigureValidation ? CollectionValidationLevel.ToString() : string.Empty,
            kind == CollectionMaintenanceKind.ConfigureValidation ? CollectionValidationAction.ToString() : string.Empty);

    private void ClearCollectionMaintenancePlan()
    {
        _collectionMaintenancePlan = null;
        CollectionMaintenancePreviewText = string.Empty;
        NotifyCollectionMaintenanceCommands();
    }

    private void NotifyCollectionMaintenanceCommands()
    {
        OnPropertyChanged(nameof(CanApplyCollectionValidationPlan));
        PreviewCollectionValidationCommand.NotifyCanExecuteChanged();
        ApplyCollectionValidationPlanCommand.NotifyCanExecuteChanged();
    }

    partial void OnCollectionValidationConfirmationChanged(string value) => NotifyCollectionMaintenanceCommands();
    partial void OnCollectionValidatorJsonChanged(string value) => ClearCollectionMaintenancePlan();
    partial void OnCollectionValidationLevelChanged(CollectionValidationLevel value) => ClearCollectionMaintenancePlan();
    partial void OnCollectionValidationActionChanged(CollectionValidationAction value) => ClearCollectionMaintenancePlan();

    #endregion

    #region CollectionPreview

    private CollectionRenameTargetPreview? _renameTargetPreview;

    [ObservableProperty]
    private string _renameTargetPreviewText = string.Empty;

    [ObservableProperty]
    private string _viewDependenciesText = string.Empty;

    private bool HasCurrentRenameTargetPreview() =>
        _renameTargetPreview is { } preview
        && preview.MatchesContext(SelectedProfile, SelectedDatabase, SelectedCollection, RenameCollectionName);

    [RelayCommand]
    private async Task PreviewRenameTargetAsync()
    {
        if (!RenameDropTarget
            || !TryGetCollectionContext(out var profile, out var database, out var source)
            || string.IsNullOrWhiteSpace(RenameCollectionName))
        {
            return;
        }

        var target = RenameCollectionName;
        _renameTargetPreview = null;
        RenameTargetPreviewText = string.Empty;
        OnPropertyChanged(nameof(CanRenameCollection));
        RenameCollectionCommand.NotifyCanExecuteChanged();
        string? definition = null;
        if (!await RunAsync(async cancellationToken =>
            definition = await _workspace.GetCollectionDefinitionAsync(profile, database, target, cancellationToken)))
        {
            return;
        }

        if (!IsOriginalCollectionContext(profile, database, source)
            || !RenameDropTarget
            || !string.Equals(RenameCollectionName, target, StringComparison.Ordinal))
        {
            return;
        }

        _renameTargetPreview = definition is null or "{}"
            ? null
            : new CollectionRenameTargetPreview(profile, database, source, target, definition);
        RenameTargetPreviewText = _renameTargetPreview is null
            ? F("renameTargetNotFound", target)
            : F("renameTargetWillBeRemoved", target) + Environment.NewLine + definition;
        OnPropertyChanged(nameof(CanRenameCollection));
        RenameCollectionCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private async Task LoadViewDependenciesAsync()
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var view))
        {
            return;
        }

        ViewDependencyResolution? dependencies = null;
        if (!await RunAsync(async cancellationToken =>
            {
                dependencies = await _collectionPreviews.LoadDependenciesAsync(profile, database, view, cancellationToken);
            }))
        {
            return;
        }

        if (!IsOriginalCollectionContext(profile, database, view))
        {
            return;
        }

        var chain = string.Join(" → ", new[] { view }.Concat(dependencies!.Chain));
        var detail = dependencies.CycleAt is { } cycle
            ? F("viewDependencyCycle", cycle)
            : dependencies.MissingAt is { } missing
                ? F("viewDependencyMissing", missing)
                : dependencies.IsTruncated
                    ? F("viewDependencyLimit", ViewDependencyChain.MaximumDepth)
                    : T("viewDependencyResolved");
        ViewDependenciesText = F("viewDependencyChain", chain) + Environment.NewLine
            + detail + Environment.NewLine + T("viewDependencyScope");
    }

    #endregion

    #region DatabaseAdmin

    [ObservableProperty]
    private decimal? _exportDocumentsPerCollectionLimit = 100_000;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCreateDatabase))]
    [NotifyCanExecuteChangedFor(nameof(CreateDatabaseCommand))]
    private string _newDatabaseName = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCreateDatabase))]
    [NotifyCanExecuteChangedFor(nameof(CreateDatabaseCommand))]
    private string _newDatabaseInitialCollection = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanCreateDatabase))]
    [NotifyCanExecuteChangedFor(nameof(CreateDatabaseCommand))]
    private string _newDatabaseConfirmation = string.Empty;

    [ObservableProperty]
    private string _exportResults = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanImportDatabase))]
    [NotifyCanExecuteChangedFor(nameof(ImportDatabaseCommand))]
    private string _importSourceDirectory = string.Empty;

    [ObservableProperty]
    private bool _importUseUpsert;

    [ObservableProperty]
    private bool _importRestoreDefinitions;

    [ObservableProperty]
    private string _importConfirmation = string.Empty;

    [ObservableProperty]
    private string _importPreview = string.Empty;

    [ObservableProperty]
    private string _importDefinitionPreview = string.Empty;

    private ImportPreviewSnapshot? _importPreviewSnapshot;
    private ImportPreviewSnapshot? _definitionPreviewSnapshot;
    private bool _definitionPreviewBlocked;

    [ObservableProperty]
    private string _importResults = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanDropDatabase))]
    [NotifyCanExecuteChangedFor(nameof(DropDatabaseCommand))]
    private string _dropDatabaseConfirmation = string.Empty;

    private Guid? _activeExportOperationId;

    public bool CanExportDatabase => !IsExportInProgress
        && SelectedProfile is not null
        && !string.IsNullOrWhiteSpace(SelectedDatabase);

    public bool CanCreateDatabase => SelectedProfile is { IsReadOnly: false }
        && !string.IsNullOrWhiteSpace(NewDatabaseName)
        && !string.IsNullOrWhiteSpace(NewDatabaseInitialCollection)
        && string.Equals(NewDatabaseName.Trim(), NewDatabaseConfirmation.Trim(), StringComparison.Ordinal);

    public bool CanDropDatabase => CanExportDatabase && string.Equals(SelectedDatabase, DropDatabaseConfirmation.Trim(), StringComparison.Ordinal);

    public bool CanLoadDatabaseStats => CanExportDatabase;

    public bool CanPreviewImportDatabase => SelectedProfile is { IsReadOnly: false }
        && !string.IsNullOrWhiteSpace(SelectedDatabase)
        && !string.IsNullOrWhiteSpace(ImportSourceDirectory);

    public bool CanPreviewImportDefinitions => ImportRestoreDefinitions
        && _importPreviewSnapshot is { } preview
        && preview.Plan is not null
        && CanPreviewImportDatabase
        && ReferenceEquals(preview.Profile, SelectedProfile)
        && preview.GenerationId == SelectedProfile?.SourceGenerationId
        && string.Equals(preview.Database, SelectedDatabase, StringComparison.Ordinal)
        && string.Equals(preview.SourceDirectory, ImportSourceDirectory.Trim(), StringComparison.Ordinal);

    public bool CanImportDatabase => CanPreviewImportDatabase
        && _importPreviewSnapshot is { } preview
        && preview.Plan is { CanImport: true }
        && ReferenceEquals(preview.Profile, SelectedProfile)
        && preview.GenerationId == SelectedProfile?.SourceGenerationId
        && string.Equals(preview.Database, SelectedDatabase, StringComparison.Ordinal)
        && string.Equals(preview.SourceDirectory, ImportSourceDirectory.Trim(), StringComparison.Ordinal)
        && preview.Policy == (ImportUseUpsert ? DatabaseImportDuplicatePolicy.Upsert : DatabaseImportDuplicatePolicy.Reject)
        && preview.RestoreDefinitions == ImportRestoreDefinitions
        && (!preview.RestoreDefinitions || ReferenceEquals(preview, _definitionPreviewSnapshot) && !_definitionPreviewBlocked)
        && string.Equals(ImportConfirmation, preview.Database, StringComparison.Ordinal)
        && (SelectedImportCheckpoint is null || IsRecoveryVerified(ImportCheckpointKind.LogicalPackage));

    partial void OnImportSourceDirectoryChanged(string value) => InvalidateImportPreview();
    partial void OnImportUseUpsertChanged(bool value) => InvalidateImportPreview();
    partial void OnImportRestoreDefinitionsChanged(bool value) => InvalidateImportPreview();
    partial void OnImportConfirmationChanged(string value) => NotifyImportCommandState();

    private void NotifyImportTargetChanged()
    {
        ClearImportRecoveryForTargetChange();
        InvalidateImportPreview();
    }

    private void InvalidateImportPreview()
    {
        _importPreviewSnapshot = null;
        _definitionPreviewSnapshot = null;
        _definitionPreviewBlocked = false;
        ImportPreview = string.Empty;
        ImportDefinitionPreview = string.Empty;
        ImportConfirmation = string.Empty;
        InvalidateImportRecoveryVerification();
        NotifyImportCommandState();
    }

    private void NotifyImportCommandState()
    {
        OnPropertyChanged(nameof(CanPreviewImportDatabase));
        OnPropertyChanged(nameof(CanPreviewImportDefinitions));
        OnPropertyChanged(nameof(CanImportDatabase));
        PreviewImportDatabaseCommand.NotifyCanExecuteChanged();
        PreviewImportDefinitionsCommand.NotifyCanExecuteChanged();
        ImportDatabaseCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanPreviewImportDatabase))]
    private async Task PreviewImportDatabaseAsync()
    {
        if (SelectedProfile is not { IsReadOnly: false } profile
            || string.IsNullOrWhiteSpace(SelectedDatabase)
            || string.IsNullOrWhiteSpace(ImportSourceDirectory)) return;

        var database = SelectedDatabase;
        var sourceDirectory = ImportSourceDirectory.Trim();
        var policy = ImportUseUpsert ? DatabaseImportDuplicatePolicy.Upsert : DatabaseImportDuplicatePolicy.Reject;
        _definitionPreviewSnapshot = null;
        _definitionPreviewBlocked = false;
        ImportDefinitionPreview = string.Empty;
        var pending = new ImportPreviewSnapshot(profile, profile.SourceGenerationId,
            database, sourceDirectory, policy, ImportRestoreDefinitions, null);
        _importPreviewSnapshot = pending;
        ImportPreview = T("databaseImportPlanLoading");
        NotifyImportCommandState();

        var request = new DatabaseImportRequest(sourceDirectory, database, policy, database, ImportRestoreDefinitions);
        await RunAsync(async cancellationToken =>
        {
            var plan = await _workspace.PreviewDatabaseImportAsync(profile, request, cancellationToken);
            if (!ReferenceEquals(_importPreviewSnapshot, pending)
                || !ReferenceEquals(SelectedProfile, profile)
                || profile.SourceGenerationId != pending.GenerationId
                || !string.Equals(SelectedDatabase, database, StringComparison.Ordinal)
                || !string.Equals(ImportSourceDirectory.Trim(), sourceDirectory, StringComparison.Ordinal)
                || policy != (ImportUseUpsert ? DatabaseImportDuplicatePolicy.Upsert : DatabaseImportDuplicatePolicy.Reject)
                || pending.RestoreDefinitions != ImportRestoreDefinitions) return;

            var completed = pending with { Plan = plan };
            _importPreviewSnapshot = completed;
            ImportPreview = WorkspaceTransferTools.FormatDatabaseImportPreview(plan, completed.SourceDirectory);
            NotifyImportCommandState();
        });
        if (ReferenceEquals(_importPreviewSnapshot, pending))
        {
            _importPreviewSnapshot = null;
            ImportPreview = T("databaseImportPlanFailed");
            NotifyImportCommandState();
        }
    }

    [RelayCommand(CanExecute = nameof(CanPreviewImportDefinitions))]
    private async Task PreviewImportDefinitionsAsync()
    {
        if (_importPreviewSnapshot is not { RestoreDefinitions: true } preview || !CanPreviewImportDefinitions)
            return;

        _definitionPreviewSnapshot = null;
        _definitionPreviewBlocked = false;
        ImportDefinitionPreview = T("definitionPreviewLoading");
        NotifyImportCommandState();
        await RunAsync(async cancellationToken =>
        {
            var plan = await _workspace.PreviewDatabaseImportDefinitionsAsync(preview.Profile,
                preview.SourceDirectory, preview.Database, cancellationToken);
            if (!ReferenceEquals(_importPreviewSnapshot, preview)
                || !ReferenceEquals(SelectedProfile, preview.Profile)
                || SelectedProfile?.SourceGenerationId != preview.GenerationId
                || !string.Equals(SelectedDatabase, preview.Database, StringComparison.Ordinal)) return;
            _definitionPreviewBlocked = plan.Items.Any(item => item.Status == DatabaseDefinitionPlannedStatus.Blocked);
            _definitionPreviewSnapshot = preview;
            ImportDefinitionPreview = WorkspaceTransferTools.FormatDefinitionImportPreview(plan);
            NotifyImportCommandState();
        });
        if (ReferenceEquals(_importPreviewSnapshot, preview) && _definitionPreviewSnapshot is null)
            ImportDefinitionPreview = T("definitionPreviewFailed");
    }

    [RelayCommand(CanExecute = nameof(CanExportDatabase))]
    private async Task ExportDatabaseAsync()
    {
        if (!CanExportDatabase || SelectedProfile is null || string.IsNullOrWhiteSpace(SelectedDatabase))
        {
            return;
        }

        var profile = SelectedProfile;
        var generationId = profile.SourceGenerationId;
        var database = SelectedDatabase;
        var operationId = Guid.NewGuid();
        _activeExportOperationId = operationId;
        IsExportInProgress = true;
        ExportProgress = string.Empty;
        ExportProgressValue = 0;
        try
        {
            await RunAsync(async cancellationToken =>
            {
                var request = new DatabaseExportRequest(database, decimal.ToInt32(ExportDocumentsPerCollectionLimit ?? 100_000))
                {
                    Progress = new Progress<DatabaseExportProgress>(progress =>
                    {
                        if (!IsCurrentExportTarget(operationId, profile, generationId, database)) return;
                        (ExportProgress, ExportProgressValue) = WorkspaceTransferTools.FormatExportProgress(progress);
                    })
                };
                var result = await _workspace.ExportDatabaseAsync(profile, request, cancellationToken);
                if (!IsCurrentExportTarget(operationId, profile, generationId, database)) return;
                ExportResults = F("databaseExportSummary", result.CollectionCount, result.DocumentCount) + Environment.NewLine
                    + F("folderLine", result.OutputDirectory) + Environment.NewLine
                    + T("manifestLine") + (result.IsTruncated ? Environment.NewLine + T("exportLimitWarning") : string.Empty);
                StatusMessage = F("databaseExported", result.DocumentCount);
            });
        }
        finally
        {
            if (_activeExportOperationId == operationId)
                IsExportInProgress = false;
        }
    }

    private bool IsCurrentExportTarget(Guid operationId, ConnectionProfile profile, Guid? generationId, string database) =>
        _activeExportOperationId == operationId
        && ReferenceEquals(profile, SelectedProfile)
        && generationId == SelectedProfile?.SourceGenerationId
        && string.Equals(database, SelectedDatabase, StringComparison.Ordinal);

    [RelayCommand(CanExecute = nameof(CanImportDatabase))]
    private async Task ImportDatabaseAsync()
    {
        if (!CanImportDatabase || _importPreviewSnapshot is not { } preview)
        {
            return;
        }

        var request = new DatabaseImportRequest(preview.SourceDirectory, preview.Database,
            preview.Policy, ImportConfirmation, preview.RestoreDefinitions)
        {
            PreviewFingerprint = preview.Plan!.Fingerprint,
            RestartCheckpointId = IsRecoveryVerified(ImportCheckpointKind.LogicalPackage)
                ? SelectedImportCheckpoint?.Checkpoint.Id : null,
            Progress = new Progress<DatabaseImportProgress>(progress =>
            {
                if (!ReferenceEquals(preview.Profile, SelectedProfile)
                    || preview.GenerationId != SelectedProfile?.SourceGenerationId
                    || !string.Equals(preview.Database, SelectedDatabase, StringComparison.Ordinal)) return;
                ImportResults = WorkspaceTransferTools.FormatPackageProgress(progress);
            })
        };
        request.Validate();
        if (request.RestartCheckpointId is not null) InvalidateImportRecoveryVerification();

        if (!await RunAsync(async cancellationToken =>
            {
                DatabaseImportResult result;
                try
                {
                    result = await _workspace.ImportDatabaseAsync(preview.Profile, request, cancellationToken);
                }
                catch (DatabaseImportPreviewStaleException)
                {
                    if (ReferenceEquals(preview, _importPreviewSnapshot))
                    {
                        InvalidateImportPreview();
                        ImportPreview = T("databaseImportPlanStale");
                    }
                    throw;
                }
                catch (DatabaseDefinitionRestoreException exception)
                {
                    if (ReferenceEquals(preview.Profile, SelectedProfile)
                        && preview.GenerationId == SelectedProfile?.SourceGenerationId
                        && string.Equals(preview.Database, SelectedDatabase, StringComparison.Ordinal))
                    {
                        ImportResults = WorkspaceTransferTools.FormatDefinitionRestoreReport(exception.Report);
                        if (exception.OutcomeMayBePartial)
                        {
                            ImportResults += Environment.NewLine + T("definitionRestoreOutcomeMayBePartial");
                        }
                    }

                    throw;
                }
                if (!ReferenceEquals(preview.Profile, SelectedProfile)
                    || preview.GenerationId != SelectedProfile?.SourceGenerationId
                    || !string.Equals(preview.Database, SelectedDatabase, StringComparison.Ordinal)) return;
                if (request.RestartCheckpointId is { } completedCheckpoint)
                {
                    if (ReferenceEquals(preview, _importPreviewSnapshot)) ImportConfirmation = string.Empty;
                    RemoveCompletedImportCheckpoint(completedCheckpoint);
                }
                ImportResults = F("databaseImportSummary", result.CollectionCount, result.DocumentCount, result.SourceDirectory, result.TargetDatabase,
                    request.DuplicatePolicy == DatabaseImportDuplicatePolicy.Upsert ? T("importPolicyUpsert") : T("importPolicyReject"));
                if (result.DefinitionRestoreReport is { } definitionsReport)
                {
                    ImportResults += Environment.NewLine + WorkspaceTransferTools.FormatDefinitionRestoreReport(definitionsReport);
                }
                StatusMessage = F("databaseImported", result.DocumentCount);
            }))
        {
            return;
        }

        if (ReferenceEquals(preview.Profile, SelectedProfile)
            && preview.GenerationId == SelectedProfile?.SourceGenerationId
            && string.Equals(preview.Database, SelectedDatabase, StringComparison.Ordinal))
            await LoadCollectionsAsync(preview.Database);
    }

    [RelayCommand(CanExecute = nameof(CanLoadDatabaseStats))]
    private async Task LoadDatabaseStatsAsync()
    {
        if (SelectedProfile is null || string.IsNullOrWhiteSpace(SelectedDatabase))
        {
            return;
        }

        await RunAsync(async cancellationToken =>
        {
            AdministrationResults = await _workspace.GetDatabaseStatsAsync(SelectedProfile, SelectedDatabase, cancellationToken);
            StatusMessage = F("databaseStatsLoaded", SelectedDatabase);
        });
    }

    [RelayCommand(CanExecute = nameof(CanDropDatabase))]
    private async Task DropDatabaseAsync()
    {
        if (SelectedProfile is null || string.IsNullOrWhiteSpace(SelectedDatabase))
        {
            return;
        }

        var database = SelectedDatabase;
        if (!await RunAsync(cancellationToken => _workspace.DropDatabaseAsync(
            SelectedProfile,
            new DatabaseDropRequest(database, DropDatabaseConfirmation),
            cancellationToken)))
        {
            return;
        }

        DropDatabaseConfirmation = string.Empty;
        Collections.Clear();
        SelectedCollection = null;
        SelectedDatabase = null;
        await LoadDatabasesAsync();
        await RecordAuditAsync("database.drop", SelectedProfile, database, null, T("databaseRemoved").Replace("{0}", database, StringComparison.Ordinal));
        StatusMessage = F("databaseRemoved", database);
    }

    [RelayCommand(CanExecute = nameof(CanCreateDatabase))]
    private async Task CreateDatabaseAsync()
    {
        if (SelectedProfile is null)
        {
            return;
        }

        var request = new DatabaseCreateRequest(NewDatabaseName, NewDatabaseInitialCollection, NewDatabaseConfirmation);
        if (!await RunAsync(cancellationToken => _workspace.CreateDatabaseAsync(SelectedProfile, request, cancellationToken)))
        {
            return;
        }

        var database = request.Database.Trim();
        var collection = request.InitialCollection.Trim();
        NewDatabaseName = string.Empty;
        NewDatabaseInitialCollection = string.Empty;
        NewDatabaseConfirmation = string.Empty;
        await LoadDatabasesAsync();
        SelectedDatabase = database;
        await RecordAuditAsync("database.create", SelectedProfile, database, collection, F("databaseCreated", database, collection));
        StatusMessage = F("databaseCreated", database, collection);
    }

    #endregion

    #region Documents

    [ObservableProperty]
    private string _documentJson = "{\n  \n}";

    [ObservableProperty]
    private string _bulkDocumentsJson = "[\n  {\n    \n  }\n]";

    [ObservableProperty]
    private decimal? _bulkMaximumDocuments = 1_000;

    [ObservableProperty]
    private bool _bulkOrdered = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanPreviewDocument))]
    [NotifyCanExecuteChangedFor(nameof(PreviewDocumentCommand))]
    private string _mutationFilter = "{\n  \n}";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanDuplicatePreviewDocument))]
    [NotifyCanExecuteChangedFor(nameof(DuplicatePreviewDocumentCommand))]
    private string _documentPreview = T("documentPreviewInitial");

    [ObservableProperty]
    private bool _deleteManyDocuments;

    [ObservableProperty]
    private string _updateJson = "{\n  \"$set\": { }\n}";

    [ObservableProperty]
    private string _updateArrayFiltersJson = string.Empty;

    [ObservableProperty]
    private bool _updateUpsert;

    [ObservableProperty]
    private string _findAndModifyResult = T("findModifyInitial");

    private long _mutationTargetRevision;
    internal Func<string, Task<bool>>? ConfirmDestructiveChange { get; set; }

    partial void OnMutationFilterChanged(string value) => DocumentPreview = T("documentPreviewInitial");

    private bool TryGetWriteContext(out ConnectionProfile profile, out string database, out string collection)
    {
        if (!TryGetCollectionContext(out profile, out database, out collection)) return false;
        if (!profile.IsReadOnly) return true;
        StatusMessage = T("mutationReadOnlyBlocked");
        return false;
    }

    private async Task<bool> ConfirmChangeAsync(ConnectionProfile profile, string database, string collection,
        string detail, string action, Func<bool> inputsUnchanged)
    {
        if (ConfirmDestructiveChange is not { } confirm) return false;
        var revision = _mutationTargetRevision;
        var target = $"{profile.Name} › {database} › {collection} · {profile.RoutingLabel}";
        if (!await confirm($"{target}\n{detail}\n{action}?")) return false;
        if (ReferenceEquals(confirm, ConfirmDestructiveChange) && revision == _mutationTargetRevision
            && IsCurrentCollectionTarget(profile, database, collection) && inputsUnchanged()) return true;
        StatusMessage = T("mutationChangedReview");
        return false;
    }

    public bool CanPreviewDocument => CanExecuteQuery && !string.IsNullOrWhiteSpace(MutationFilter) && !string.Equals(MutationFilter.Trim(), "{}", StringComparison.Ordinal);

    public bool CanDuplicatePreviewDocument => CanExecuteQuery && DocumentPreview.TrimStart().StartsWith('{');

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private async Task InsertDocumentAsync()
    {
        if (!TryGetWriteContext(out var profile, out var database, out var collection))
        {
            return;
        }

        var document = DocumentJson;
        await RunAsync(async cancellationToken =>
        {
            StatusMessage = await _documentTools.InsertAsync(
                profile, database, collection, document, cancellationToken);
        });
    }

    [RelayCommand(CanExecute = nameof(CanPreviewDocument))]
    private async Task PreviewDocumentAsync()
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var collection))
        {
            return;
        }

        var revision = _mutationTargetRevision;
        var filter = MutationFilter;
        await RunAsync(async cancellationToken =>
        {
            var preview = await _documentTools.PreviewAsync(profile, database, collection, filter, cancellationToken);
            if (revision == _mutationTargetRevision && IsCurrentCollectionTarget(profile, database, collection) && filter == MutationFilter)
                (DocumentPreview, StatusMessage) = preview;
        });
    }

    [RelayCommand(CanExecute = nameof(CanDuplicatePreviewDocument))]
    private void DuplicatePreviewDocument()
    {
        try
        {
            DocumentJson = DocumentDuplicateDraft.CreateWithoutId(DocumentPreview);
            StatusMessage = T("duplicateDraft");
        }
        catch (ArgumentException exception)
        {
            SetError(DesktopOperationErrorMessages.Describe(exception));
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private async Task InsertManyDocumentsAsync()
    {
        if (!TryGetWriteContext(out var profile, out var database, out var collection))
        {
            return;
        }

        var (documents, maximum, ordered) = (BulkDocumentsJson, BulkMaximumDocuments, BulkOrdered);
        await RunAsync(async cancellationToken =>
        {
            StatusMessage = await _documentTools.InsertManyAsync(
                profile, database, collection, documents, maximum, ordered, cancellationToken);
        });
    }

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private async Task ReplaceDocumentAsync()
    {
        if (!TryGetWriteContext(out var profile, out var database, out var collection))
        {
            return;
        }

        var (filter, document) = (MutationFilter, DocumentJson);
        if (!await ConfirmChangeAsync(profile, database, collection, F("filterDetail", filter), T("replaceByFilter"),
            () => filter == MutationFilter && document == DocumentJson)) return;
        await RunAsync(async cancellationToken =>
        {
            StatusMessage = await _documentTools.ReplaceAsync(
                profile, database, collection, filter, document, cancellationToken);
        });
    }

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private async Task UpdateDocumentAsync()
    {
        if (!TryGetWriteContext(out var profile, out var database, out var collection))
        {
            return;
        }

        var (filter, update, upsert, arrayFilters) = (MutationFilter, UpdateJson, UpdateUpsert, UpdateArrayFiltersJson);
        await RunAsync(async cancellationToken =>
        {
            StatusMessage = await _documentTools.UpdateAsync(
                profile, database, collection, filter, update, upsert, arrayFilters, cancellationToken);
        });
    }

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private async Task FindAndModifyAsync()
    {
        if (!TryGetWriteContext(out var profile, out var database, out var collection))
        {
            return;
        }

        var (filter, update, upsert, arrayFilters) = (MutationFilter, UpdateJson, UpdateUpsert, UpdateArrayFiltersJson);
        await RunAsync(async cancellationToken =>
        {
            (FindAndModifyResult, StatusMessage) = await _documentTools.FindAndModifyAsync(
                profile, database, collection, filter, update, upsert, arrayFilters, cancellationToken);
        });
    }

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private async Task DeleteDocumentAsync()
    {
        if (!TryGetWriteContext(out var profile, out var database, out var collection))
        {
            return;
        }

        var (filter, many) = (MutationFilter, DeleteManyDocuments);
        var detail = F("filterDetail", filter) + (many ? "\n" + T("allMatchesAffected") : "");
        if (!await ConfirmChangeAsync(profile, database, collection, detail, T("deleteByFilter"),
            () => filter == MutationFilter && many == DeleteManyDocuments)) return;
        await RunAsync(async cancellationToken =>
        {
            StatusMessage = await _documentTools.DeleteAsync(
                profile, database, collection, filter, many, cancellationToken);
        });
    }

    #endregion

    #region Identifiers

    [ObservableProperty]
    private string _identifierSnippet = LocalizationViewModel.Current.Resolve("identifierSnippetInitial");

    [ObservableProperty]
    private string _identifierExtendedJsonSnippet = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IdentifierLabel))]
    private UuidRepresentation _uuidRepresentation = UuidRepresentation.Standard;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IdentifierLabel))]
    private IdentifierRepresentationMode _identifierMode = IdentifierRepresentationMode.Standard;

    public string IdentifierLabel => LocalizationViewModel.Current.Format("identifierLabel", IdentifierRepresentationService.DisplayName(IdentifierMode), UuidCodec.DisplayName(UuidRepresentation), UuidCodec.SubType(UuidRepresentation));

    [ObservableProperty]
    private string _identifierInput = "";

    [ObservableProperty]
    private string _identifierInterpretation = LocalizationViewModel.Current.Resolve("identifierInterpretationInitial");

    /// <summary>ObjectId mode generates an ObjectId, UUID v4 mode a UUID v4 and Standard one of each; both lines write the same values.</summary>
    [RelayCommand]
    private void GenerateIdentifier()
    {
        var generated = IdentifierRepresentationService.Generate(new(IdentifierMode, UuidRepresentation));
        IdentifierSnippet = string.Join("\n", generated.Select(value => value.Script));
        IdentifierExtendedJsonSnippet = string.Join("\n", generated.Select(value => value.ExtendedJson));
        StatusMessage = LocalizationViewModel.Current.Format("identifierGenerated", IdentifierRepresentationService.DisplayName(IdentifierMode));
    }

    /// <summary>Interprets pasted text with the central parser; wrappers and constructors keep their explicit BSON type.</summary>
    [RelayCommand]
    private void InterpretIdentifier()
    {
        try
        {
            var value = IdentifierRepresentationService.ParseIdentifier(IdentifierInput, new(IdentifierMode, UuidRepresentation));
            var kind = value.Kind switch
            {
                IdentifierKind.ObjectId => LocalizationViewModel.Current.Resolve("identifierObjectIdType"),
                IdentifierKind.Uuid => LocalizationViewModel.Current.Format("identifierUuidType", value.ExtendedJson.Contains("\"subType\":\"03\"", StringComparison.Ordinal) ? "3" : "4"),
                _ => LocalizationViewModel.Current.Resolve("unknownLegacyUuidValue")
            };
            var lines = new List<string>
            {
                LocalizationViewModel.Current.Format("identifierTypeLine", kind, value.IsExplicitType ? LocalizationViewModel.Current.Resolve("identifierExplicit") : LocalizationViewModel.Current.Resolve("identifierInferred")),
                LocalizationViewModel.Current.Format("identifierValueLine", value.Text),
                LocalizationViewModel.Current.Format("identifierCanonicalLine", value.ExtendedJson)
            };
            if (value.UuidEquivalent is { } uuid) lines.Add(LocalizationViewModel.Current.Format("equivalentUuidNote", uuid));
            lines.Add(LocalizationViewModel.Current.Format("identifierFilterLine", value.Text));
            IdentifierInterpretation = string.Join("\n", lines);
        }
        catch (FormatException exception)
        {
            IdentifierInterpretation = exception.Message;
        }
    }

    #endregion

    #region ImportRecovery

    public sealed record ImportCheckpointChoice(ImportCheckpoint Checkpoint, string Display);

    public ObservableCollection<ImportCheckpointChoice> PendingImportCheckpoints { get; } = [];

    [ObservableProperty] private ImportCheckpointChoice? _selectedImportCheckpoint;
    [ObservableProperty] private string _importRecoveryStatus = string.Empty;

    private ImportRecoveryVerification? _importRecoveryVerification;
    private long _importRecoveryListRevision;

    public bool CanLoadImportCheckpoints => SelectedProfile is not null;
    public bool CanVerifyImportRecovery => SelectedProfile is { IsReadOnly: false } profile
        && SelectedImportCheckpoint is { } choice
        && choice.Checkpoint.ProfileId == profile.Id
        && choice.Checkpoint.SourceGenerationId == profile.SourceGenerationId
        && !string.IsNullOrWhiteSpace(SelectedDatabase)
        && (choice.Checkpoint.Kind == ImportCheckpointKind.LogicalPackage
            ? !string.IsNullOrWhiteSpace(ImportSourceDirectory)
            : !string.IsNullOrWhiteSpace(StandaloneSourceFile));

    public bool ShowPackageRestartAction =>
        SelectedImportCheckpoint?.Checkpoint.Kind == ImportCheckpointKind.LogicalPackage;
    public bool ShowNormalPackageImportAction => !ShowPackageRestartAction;
    public bool ShowStandaloneRestartAction =>
        SelectedImportCheckpoint?.Checkpoint.Kind == ImportCheckpointKind.StandaloneFile;
    public bool ShowNormalStandaloneImportAction => !ShowStandaloneRestartAction;

    private bool IsRecoveryVerified(ImportCheckpointKind kind) =>
        SelectedImportCheckpoint is { } choice
        && choice.Checkpoint.Kind == kind
        && _importRecoveryVerification is { Decision.CanRestartFromBeginning: true } verification
        && verification.CheckpointId == choice.Checkpoint.Id
        && ReferenceEquals(verification.Profile, SelectedProfile)
        && verification.GenerationId == SelectedProfile?.SourceGenerationId
        && string.Equals(verification.Signature, CurrentRecoverySignature(), StringComparison.Ordinal);

    private string CurrentRecoverySignature() => JsonSerializer.Serialize(new
    {
        ProfileId = SelectedProfile?.Id,
        GenerationId = SelectedProfile?.SourceGenerationId,
        SelectedDatabase,
        SourceDirectory = ImportSourceDirectory.Trim(),
        ImportUseUpsert,
        ImportRestoreDefinitions,
        SourceFile = StandaloneSourceFile.Trim(),
        TargetCollection = StandaloneTargetCollection.Trim(),
        StandaloneUseCsv,
        StandaloneUseJsonArray,
        StandaloneUseUpsert,
        StandaloneMappingJson
    });

    partial void OnSelectedImportCheckpointChanged(ImportCheckpointChoice? value)
    {
        InvalidateImportRecoveryVerification();
        ImportRecoveryStatus = value is null ? T("importRecoverySelect") : T("importRecoveryReselect");
    }

    private void InvalidateImportRecoveryVerification()
    {
        _importRecoveryVerification = null;
        if (SelectedImportCheckpoint is not null)
            ImportRecoveryStatus = T("importRecoveryReselect");
        OnPropertyChanged(nameof(CanVerifyImportRecovery));
        OnPropertyChanged(nameof(ShowPackageRestartAction));
        OnPropertyChanged(nameof(ShowNormalPackageImportAction));
        OnPropertyChanged(nameof(ShowStandaloneRestartAction));
        OnPropertyChanged(nameof(ShowNormalStandaloneImportAction));
        VerifyImportRecoveryCommand.NotifyCanExecuteChanged();
        NotifyImportCommandState();
        NotifyStandaloneImportState();
    }

    private void ClearImportRecoveryForTargetChange()
    {
        _importRecoveryListRevision++;
        PendingImportCheckpoints.Clear();
        SelectedImportCheckpoint = null;
        InvalidateImportRecoveryVerification();
        ImportRecoveryStatus = string.Empty;
        OnPropertyChanged(nameof(CanLoadImportCheckpoints));
        LoadImportCheckpointsCommand.NotifyCanExecuteChanged();
    }

    private void RemoveCompletedImportCheckpoint(Guid checkpointId)
    {
        _importRecoveryListRevision++;
        var completed = PendingImportCheckpoints.FirstOrDefault(item => item.Checkpoint.Id == checkpointId);
        if (SelectedImportCheckpoint?.Checkpoint.Id == checkpointId)
            SelectedImportCheckpoint = null;
        if (completed is not null)
            PendingImportCheckpoints.Remove(completed);
        if (SelectedImportCheckpoint is null || ImportRecoveryStatus == T("importRecoveryLoading"))
            ImportRecoveryStatus = PendingImportCheckpoints.Count == 0
                ? T("importRecoveryNone") : T("importRecoverySelect");
    }

    [RelayCommand(CanExecute = nameof(CanLoadImportCheckpoints))]
    private async Task LoadImportCheckpointsAsync()
    {
        var profile = SelectedProfile;
        if (profile is null) return;
        var generation = profile.SourceGenerationId;
        var revision = ++_importRecoveryListRevision;
        ImportRecoveryStatus = T("importRecoveryLoading");
        await RunAsync(async cancellationToken =>
        {
            IReadOnlyList<ImportCheckpoint> pending;
            try { pending = await _workspace.GetPendingImportCheckpointsAsync(cancellationToken); }
            catch
            {
                if (revision == _importRecoveryListRevision && ReferenceEquals(profile, SelectedProfile))
                    ImportRecoveryStatus = T("importRecoveryUnavailable");
                throw;
            }
            if (revision != _importRecoveryListRevision || !ReferenceEquals(profile, SelectedProfile)
                || generation != SelectedProfile?.SourceGenerationId) return;
            PendingImportCheckpoints.Clear();
            SelectedImportCheckpoint = null;
            foreach (var item in pending.Where(item => item.ProfileId == profile.Id
                         && item.SourceGenerationId == generation).OrderByDescending(item => item.UpdatedAtUtc))
            {
                var kind = item.Kind == ImportCheckpointKind.LogicalPackage
                    ? T("importRecoveryPackage") : T("importRecoveryFile");
                var state = item.State switch
                {
                    ImportCheckpointState.Prepared => T("importRecoveryPrepared"),
                    ImportCheckpointState.Writing => T("importRecoveryWriting"),
                    _ => T("importRecoveryNeedsReview")
                };
                var target = item.TargetCollection is null ? item.TargetDatabase
                    : item.TargetDatabase + "." + item.TargetCollection;
                PendingImportCheckpoints.Add(new ImportCheckpointChoice(item,
                    F("importRecoveryItem", kind, target, state, item.ProcessedDocuments,
                        item.TotalDocuments, item.UpdatedAtUtc.ToLocalTime().ToString("g", CultureInfo.InvariantCulture))));
            }
            ImportRecoveryStatus = PendingImportCheckpoints.Count == 0
                ? T("importRecoveryNone") : T("importRecoverySelect");
        });
    }

    [RelayCommand(CanExecute = nameof(CanVerifyImportRecovery))]
    private async Task VerifyImportRecoveryAsync()
    {
        if (SelectedProfile is not { IsReadOnly: false } profile
            || SelectedImportCheckpoint is not { } choice
            || SelectedDatabase is not { } database) return;
        var checkpoint = choice.Checkpoint;
        var signature = CurrentRecoverySignature();
        var generation = profile.SourceGenerationId;
        DatabaseImportRequest? packageRequest = null;
        StandaloneImportRequest? fileRequest = null;
        try
        {
            if (checkpoint.Kind == ImportCheckpointKind.LogicalPackage)
            {
                var policy = ImportUseUpsert ? DatabaseImportDuplicatePolicy.Upsert : DatabaseImportDuplicatePolicy.Reject;
                packageRequest = new DatabaseImportRequest(ImportSourceDirectory.Trim(), database, policy,
                    database, ImportRestoreDefinitions).Validate();
            }
            else
            {
                var schema = WorkspaceTransferTools.BuildStandaloneSchema(
                    StandaloneMappingJson, StandaloneUseCsv, StandaloneUseJsonArray, nameof(StandaloneMappingJson));
                var policy = StandaloneUseUpsert ? DatabaseImportDuplicatePolicy.Upsert : DatabaseImportDuplicatePolicy.Reject;
                fileRequest = new StandaloneImportRequest(StandaloneSourceFile.Trim(), database,
                    StandaloneTargetCollection.Trim(), schema, policy, database).Validate();
            }
        }
        catch (ArgumentException)
        {
            ImportRecoveryStatus = T("importRecoveryInvalidPlan");
            return;
        }
        InvalidateImportRecoveryVerification();
        ImportRecoveryStatus = T("importRecoveryChecking");
        await RunAsync(async cancellationToken =>
        {
            ImportRestartDecision decision;
            try
            {
                if (packageRequest is not null)
                    decision = await _workspace.InspectDatabaseImportRestartAsync(profile, packageRequest,
                        checkpoint.Id, cancellationToken);
                else
                    decision = await _workspace.InspectStandaloneImportRestartAsync(profile, fileRequest!,
                        checkpoint.Id, cancellationToken);
            }
            catch
            {
                if (ReferenceEquals(profile, SelectedProfile)
                    && SelectedImportCheckpoint?.Checkpoint.Id == checkpoint.Id)
                    ImportRecoveryStatus = T("importRecoveryUnavailable");
                throw;
            }

            if (!ReferenceEquals(profile, SelectedProfile)
                || generation != SelectedProfile?.SourceGenerationId
                || SelectedImportCheckpoint?.Checkpoint.Id != checkpoint.Id
                || !string.Equals(signature, CurrentRecoverySignature(), StringComparison.Ordinal)) return;
            ImportRecoveryStatus = RecoveryDecisionText(decision);
            if (decision.CanRestartFromBeginning)
                _importRecoveryVerification = new ImportRecoveryVerification(profile,
                    generation, checkpoint.Id, signature, decision);
            NotifyImportCommandState();
            NotifyStandaloneImportState();
        });
    }

    private static string RecoveryDecisionText(ImportRestartDecision decision) => decision.ReasonCode switch
    {
        "restart-from-beginning" => T("importRecoveryEligible"),
        "profile-changed" => T("importRecoveryProfileChanged"),
        "source-changed" => T("importRecoverySourceChanged"),
        "plan-changed" => T("importRecoveryPlanChanged"),
        "target-not-empty" => T("importRecoveryTargetOccupied"),
        "kind-changed" or "destination-changed" => T("importRecoveryDestinationChanged"),
        "checkpoint-missing" => T("importRecoveryMissing"),
        _ => T("importRecoveryUnavailable")
    };

    #endregion

    #region Indexes

    [ObservableProperty]
    private string _indexKeys = "{ \"campo\": 1 }";

    [ObservableProperty]
    private string _indexName = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanDropIndex))]
    [NotifyCanExecuteChangedFor(nameof(DropIndexCommand))]
    private string _indexNameToDrop = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSetIndexVisibility))]
    [NotifyCanExecuteChangedFor(nameof(SetIndexVisibilityCommand))]
    private string _indexNameForVisibility = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSetIndexVisibility))]
    [NotifyCanExecuteChangedFor(nameof(SetIndexVisibilityCommand))]
    private string _indexVisibilityConfirmation = string.Empty;

    [ObservableProperty]
    private bool _indexVisibilityHidden;

    [ObservableProperty]
    private bool _indexIsUnique;

    [ObservableProperty]
    private bool _indexIsSparse;

    [ObservableProperty]
    private bool _indexIsHidden;

    [ObservableProperty]
    private decimal? _indexExpireAfterSeconds;

    [ObservableProperty]
    private string _indexPartialFilter = string.Empty;

    [ObservableProperty]
    private string _indexCollation = string.Empty;

    [ObservableProperty]
    private string _indexWildcardProjection = string.Empty;

    [ObservableProperty]
    private string _indexResults = string.Empty;

    partial void OnIndexResultsChanged(string value) { }

    public bool CanDropIndex => CanExecuteQuery && !string.IsNullOrWhiteSpace(IndexNameToDrop);

    public bool CanSetIndexVisibility => CanExecuteQuery
        && !string.IsNullOrWhiteSpace(IndexNameForVisibility)
        && string.Equals(IndexNameForVisibility.Trim(), IndexVisibilityConfirmation.Trim(), StringComparison.Ordinal);

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private async Task LoadIndexesAsync()
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var collection))
        {
            return;
        }

        await RunAsync(async cancellationToken =>
        {
            var indexes = await _workspace.GetIndexesAsync(profile, database, collection, cancellationToken);
            if (IsCurrentCollectionTarget(profile, database, collection))
            {
                IndexResults = indexes.Count == 0 ? T("noIndexes") : string.Join(Environment.NewLine + Environment.NewLine, indexes);
                StatusMessage = F("indexesLoaded", indexes.Count);
            }
        });
    }

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private async Task LoadIndexDiagnosticsAsync()
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var collection))
        {
            return;
        }

        await RunAsync(async cancellationToken =>
        {
            var diagnostics = await _indexDiagnostics.ReadAsync(profile, database, collection,
                () => IsCurrentCollectionTarget(profile, database, collection), cancellationToken);
            if (diagnostics is { } result && IsCurrentCollectionTarget(profile, database, collection))
            {
                IndexResults = result.Text;
                StatusMessage = F("indexDiagnosticsLoaded", database, collection, result.Available, 4);
            }
        });
    }

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private async Task CreateIndexAsync()
    {
        if (!TryGetWriteContext(out var profile, out var database, out var collection))
        {
            return;
        }

        var request = new IndexCreateRequest(
            database,
            collection,
            IndexKeys,
            IndexName,
            IndexIsUnique,
            IndexIsSparse,
            IndexExpireAfterSeconds is null ? null : decimal.ToInt32(IndexExpireAfterSeconds.Value),
            string.IsNullOrWhiteSpace(IndexPartialFilter) ? null : IndexPartialFilter,
            string.IsNullOrWhiteSpace(IndexCollation) ? null : IndexCollation,
            IndexIsHidden,
            string.IsNullOrWhiteSpace(IndexWildcardProjection) ? null : IndexWildcardProjection);
        request.Validate();

        var revision = _mutationTargetRevision;
        await RunAsync(async cancellationToken =>
        {
            var before = await _workspace.GetIndexesAsync(profile, database, collection, cancellationToken);
            EnsureIndexWriteCurrent(revision, cancellationToken);
            var name = await _workspace.CreateIndexAsync(profile, request, cancellationToken);
            IReadOnlyList<string>? after = null;
            string? refreshError = null;
            try { after = await _workspace.GetIndexesAsync(profile, database, collection, cancellationToken); }
            catch (Exception exception) { refreshError = DesktopOperationErrorMessages.Describe(exception); }
            var auditRecorded = await RecordIndexAuditAsync("index.create", profile, database, collection, name, before, after);
            if (IsCurrentCollectionTarget(profile, database, collection))
            {
                if (after is null) IndexResults = T("indexRefreshFailed");
                else IndexResults = after.Count == 0 ? T("noIndexes") : string.Join(Environment.NewLine + Environment.NewLine, after);
                if (refreshError is not null) StatusMessage = auditRecorded
                    ? F("indexMutationRefreshFailed", name, refreshError)
                    : F("indexRefreshAndAuditFailed", name, refreshError);
                else if (!auditRecorded) StatusMessage = F("auditNotRecorded", T("indexAudit"));
                else StatusMessage = F("indexCreated", name);
            }
            else if (refreshError is not null) StatusMessage = auditRecorded
                ? F("indexMutationRefreshFailed", name, refreshError)
                : F("indexRefreshAndAuditFailed", name, refreshError);
            else if (!auditRecorded) StatusMessage = F("auditNotRecorded", T("indexAudit"));
        });
    }

    [RelayCommand(CanExecute = nameof(CanDropIndex))]
    private async Task DropIndexAsync()
    {
        if (!TryGetWriteContext(out var profile, out var database, out var collection))
        {
            return;
        }

        var name = IndexNameToDrop.Trim();
        var request = new IndexDropRequest(database, collection, name).Validate();
        var revision = _mutationTargetRevision;
        var owner = ConfirmDestructiveChange;
        if (!await ConfirmChangeAsync(profile, database, collection, F("indexDetail", name), T("removeIndex"),
            () => name == IndexNameToDrop.Trim())) return;
        if (!await RunAsync(async cancellationToken =>
        {
            var before = await _workspace.GetIndexesAsync(profile, database, collection, cancellationToken);
            EnsureIndexWriteCurrent(revision, cancellationToken);
            if (!ReferenceEquals(owner, ConfirmDestructiveChange) || name != IndexNameToDrop.Trim())
                throw new InvalidOperationException(T("mutationChangedReview"));
            await _workspace.DropIndexAsync(profile, request, cancellationToken);
            IReadOnlyList<string>? after = null;
            string? refreshError = null;
            try { after = await _workspace.GetIndexesAsync(profile, database, collection, cancellationToken); }
            catch (Exception exception) { refreshError = DesktopOperationErrorMessages.Describe(exception); }
            var auditRecorded = await RecordIndexAuditAsync("index.drop", profile, database, collection, name, before, after);
            if (IsCurrentCollectionTarget(profile, database, collection))
            {
                if (after is null) IndexResults = T("indexRefreshFailed");
                else IndexResults = after.Count == 0 ? T("noIndexes") : string.Join(Environment.NewLine + Environment.NewLine, after);
                if (refreshError is not null) StatusMessage = auditRecorded
                    ? F("indexMutationRefreshFailed", name, refreshError)
                    : F("indexRefreshAndAuditFailed", name, refreshError);
                else if (!auditRecorded) StatusMessage = F("auditNotRecorded", T("indexAudit"));
                else StatusMessage = F("indexDropped", name);
            }
            else if (refreshError is not null) StatusMessage = auditRecorded
                ? F("indexMutationRefreshFailed", name, refreshError)
                : F("indexRefreshAndAuditFailed", name, refreshError);
            else if (!auditRecorded) StatusMessage = F("auditNotRecorded", T("indexAudit"));
        }))
        {
            return;
        }

        if (IsCurrentCollectionTarget(profile, database, collection) && string.Equals(IndexNameToDrop.Trim(), name, StringComparison.Ordinal))
            IndexNameToDrop = string.Empty;
    }

    [RelayCommand(CanExecute = nameof(CanSetIndexVisibility))]
    private async Task SetIndexVisibilityAsync()
    {
        if (!TryGetWriteContext(out var profile, out var database, out var collection))
        {
            return;
        }

        var request = new IndexVisibilityRequest(database, collection, IndexNameForVisibility, IndexVisibilityConfirmation, IndexVisibilityHidden);
        request.Validate();
        var revision = _mutationTargetRevision;
        if (!await RunAsync(async cancellationToken =>
        {
            var before = await _workspace.GetIndexesAsync(profile, database, collection, cancellationToken);
            EnsureIndexWriteCurrent(revision, cancellationToken);
            if (request.Name != IndexNameForVisibility || request.ConfirmationName != IndexVisibilityConfirmation || request.IsHidden != IndexVisibilityHidden)
                throw new InvalidOperationException(T("mutationChangedReview"));
            await _workspace.SetIndexVisibilityAsync(profile, request, cancellationToken);
            IReadOnlyList<string>? after = null;
            string? refreshError = null;
            try { after = await _workspace.GetIndexesAsync(profile, database, collection, cancellationToken); }
            catch (Exception exception) { refreshError = DesktopOperationErrorMessages.Describe(exception); }
            var auditRecorded = await RecordIndexAuditAsync("index.visibility", profile, database, collection, request.Name.Trim(), before, after);
            if (IsCurrentCollectionTarget(profile, database, collection))
            {
                if (after is null) IndexResults = T("indexRefreshFailed");
                else IndexResults = after.Count == 0 ? T("noIndexes") : string.Join(Environment.NewLine + Environment.NewLine, after);
                if (refreshError is not null) StatusMessage = auditRecorded
                    ? F("indexMutationRefreshFailed", request.Name.Trim(), refreshError)
                    : F("indexRefreshAndAuditFailed", request.Name.Trim(), refreshError);
                else if (!auditRecorded) StatusMessage = F("auditNotRecorded", T("indexAudit"));
                else StatusMessage = F("indexVisibilityChanged", request.Name.Trim());
            }
            else if (refreshError is not null) StatusMessage = auditRecorded
                ? F("indexMutationRefreshFailed", request.Name.Trim(), refreshError)
                : F("indexRefreshAndAuditFailed", request.Name.Trim(), refreshError);
            else if (!auditRecorded) StatusMessage = F("auditNotRecorded", T("indexAudit"));
        }))
        {
            return;
        }

        if (IsCurrentCollectionTarget(profile, database, collection)
            && string.Equals(IndexNameForVisibility.Trim(), request.Name.Trim(), StringComparison.Ordinal)
            && string.Equals(IndexVisibilityConfirmation.Trim(), request.ConfirmationName.Trim(), StringComparison.Ordinal))
        {
            IndexNameForVisibility = string.Empty;
            IndexVisibilityConfirmation = string.Empty;
        }
    }

    private void EnsureIndexWriteCurrent(long revision, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (revision != _mutationTargetRevision) throw new InvalidOperationException(T("mutationChangedReview"));
    }

    private bool IsCurrentCollectionTarget(ConnectionProfile profile, string database, string collection) =>
        SelectedProfile == profile
        && string.Equals(SelectedDatabase, database, StringComparison.Ordinal)
        && string.Equals(SelectedCollection, collection, StringComparison.Ordinal);

    private async Task<bool> RecordIndexAuditAsync(
        string action,
        ConnectionProfile profile,
        string database,
        string collection,
        string indexName,
        IReadOnlyList<string> before,
        IReadOnlyList<string>? after)
    {
        try
        {
            // Only the name and non-sensitive options are persisted; never store key paths, filters, collation, or connection details.
            await _workspace.SaveAuditAsync(AuditEntry.Create(action, profile.Id, database, collection,
                F("indexAuditSummary", indexName, GetIndexAuditState(before, indexName),
                    after is null ? T("unknown") : GetIndexAuditState(after, indexName))));
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string GetIndexAuditState(IEnumerable<string> indexes, string name)
    {
        foreach (var json in indexes)
        {
            try
            {
                using var document = JsonDocument.Parse(json);
                if (document.RootElement.ValueKind == JsonValueKind.Object
                    && document.RootElement.TryGetProperty("name", out var indexName)
                    && string.Equals(indexName.GetString(), name, StringComparison.Ordinal))
                {
                    var root = document.RootElement;
                    var hidden = ReadAuditBoolean(root, "hidden");
                    var unique = ReadAuditBoolean(root, "unique");
                    var sparse = ReadAuditBoolean(root, "sparse");
                    var ttl = ReadAuditTtl(root);
                    return $"present=true;hidden={hidden};unique={unique};sparse={sparse};ttl={ttl}";
                }
            }
            catch (JsonException)
            {
                // A malformed server definition cannot be treated as proof that an index exists.
            }
        }

        return "present=false";
    }

    private static string ReadAuditTtl(JsonElement document)
    {
        if (!document.TryGetProperty("expireAfterSeconds", out var ttl)) return "none";
        if (ttl.ValueKind == JsonValueKind.Number) return ttl.GetRawText();
        if (ttl.ValueKind != JsonValueKind.Object) return "unknown";

        // Preserve a canonical numeric wrapper only after checking its entire shape and value.
        using var fields = ttl.EnumerateObject();
        if (!fields.MoveNext()) return "unknown";
        var field = fields.Current;
        if (fields.MoveNext() || field.Value.ValueKind != JsonValueKind.String) return "unknown";
        var text = field.Value.GetString();
        var numeric = field.Name switch
        {
            "$numberInt" => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _),
            "$numberLong" => long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out _),
            "$numberDouble" => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value),
            "$numberDecimal" => decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _),
            _ => false
        };
        return numeric ? ttl.GetRawText() : "unknown";
    }

    private static string ReadAuditBoolean(JsonElement document, string property) =>
        document.TryGetProperty(property, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean().ToString(CultureInfo.InvariantCulture).ToLowerInvariant()
            : "unknown";

    #endregion

    #region MetricHistory

    [RelayCommand]
    private void LoadMetricHistory()
    {
        if (SelectedProfile is { } profile)
            AdministrationResults = _serverDiagnostics.LoadMetricHistory(profile);
    }

    #endregion

    #region ProfilerCapture

    /// <summary>A pending recovery ticket with its localized label; the raw profile id and state never reach the UI.</summary>
    public sealed record ProfilerCaptureChoice(ProfilerCaptureTicket Ticket, string Display);

    public ObservableCollection<ProfilerCaptureChoice> PendingProfilerCaptures { get; } = [];

    [ObservableProperty]
    private ProfilerCaptureChoice? _selectedProfilerCapture;

    [ObservableProperty]
    private string _profilerConfirmation = string.Empty;

    [ObservableProperty]
    private string _profilerCaptureWarning = string.Empty;

    [ObservableProperty]
    private string _profilerCaptureResults = string.Empty;

    private async Task LoadProfilerCaptureRecoveryAsync()
    {
        try
        {
            var pending = await _workspace.GetPendingProfilerCapturesAsync();
            var selectedId = SelectedProfilerCapture?.Ticket.Id;
            PendingProfilerCaptures.Clear();
            foreach (var ticket in pending)
                PendingProfilerCaptures.Add(DescribeProfilerCapture(ticket));
            SelectedProfilerCapture = PendingProfilerCaptures.FirstOrDefault(item => item.Ticket.Id == selectedId)
                ?? PendingProfilerCaptures.FirstOrDefault();
            ProfilerCaptureWarning = pending.Count == 0 ? string.Empty
                : F("profilerRecoveryPending", pending.Count);
        }
        catch (Exception exception)
        {
            // The template already closes the sentence; a message ending in a period would read "..".
            ProfilerCaptureWarning = F("profilerRecoveryReadFailed", exception.Message.TrimEnd().TrimEnd('.'));
        }
    }

    [RelayCommand]
    private async Task RestoreProfilerCaptureAsync()
    {
        if (SelectedProfile is not { } profile || SelectedProfilerCapture?.Ticket is not { } ticket
            || profile.Id != ticket.ProfileId || ticket.Database != ProfilerConfirmation?.Trim())
        {
            SetError(T("profilerCaptureConfirmRestore"));
            return;
        }
        var confirmation = ProfilerConfirmation.Trim();
        var submitted = false;
        var completed = await RunAsync(async cancellationToken =>
        {
            submitted = true;
            await _workspace.RestoreProfilerCaptureAsync(profile, ticket.Id,
                confirmation, cancellationToken);
        });
        await LoadProfilerCaptureRecoveryAsync();
        if (!completed)
        {
            if (submitted && PendingProfilerCaptures.Any(item => item.Ticket.Id == ticket.Id
                    && item.Ticket.State == ProfilerCaptureState.Uncertain))
            {
                if (ReferenceEquals(SelectedProfile, profile))
                    StatusMessage = T("profilerCaptureEffectUncertain");
                await RecordProfilerAuditAsync(profile, ticket.Database, "profiler.capture.restore.uncertain",
                    T("profilerCaptureEffectUncertain"));
            }
            return;
        }
        ProfilerCaptureResults = string.Empty;
        if (ReferenceEquals(SelectedProfile, profile))
            StatusMessage = F("profilerCaptureRestored", ticket.Database);
        await RecordProfilerAuditAsync(profile, ticket.Database, "profiler.capture.restore",
            F("profilerCaptureRestored", ticket.Database));
    }
    internal ProfilerCaptureChoice DescribeProfilerCapture(ProfilerCaptureTicket ticket)
    {
        var profileName = Profiles.FirstOrDefault(item => item.Id == ticket.ProfileId)?.Name
            ?? (SelectedProfile?.Id == ticket.ProfileId ? SelectedProfile.Name : T("profilerRecoveryUnknownProfile"));
        var state = ticket.State switch
        {
            ProfilerCaptureState.Prepared => T("profilerRecoveryPrepared"),
            ProfilerCaptureState.Active => T("profilerRecoveryActive"),
            _ => T("profilerRecoveryUncertain")
        };
        return new ProfilerCaptureChoice(ticket, F("profilerRecoveryItem", profileName, ticket.Database, state,
            ticket.StartedAtUtc.ToLocalTime().ToString("g", CultureInfo.InvariantCulture)));
    }

    private async Task RecordProfilerAuditAsync(ConnectionProfile profile, string database, string action, string summary)
    {
        try
        {
            await _workspace.SaveAuditAsync(AuditEntry.Create(action, profile.Id, database, null, summary));
        }
        catch (Exception exception)
        {
            if (ReferenceEquals(SelectedProfile, profile)
                && string.Equals(SelectedDatabase, database, StringComparison.Ordinal))
                StatusMessage = summary + " " + F("auditNotRecorded", exception.Message);
        }
    }

    #endregion

    #region Profiles

    private Guid? _editingProfileId;

    /// <summary>Invoked after a profile is persisted, for preferences stored outside the profile.</summary>
    public Func<ConnectionProfile, Task>? ProfileSaved { get; set; }
    /// <summary>Profile edited or duplicated by the open editor; null for a new profile.</summary>
    public Guid? ProfileEditorSourceId { get; private set; }

    public ObservableCollection<ConnectionProfile> Profiles { get; } = [];

    [ObservableProperty]
    private bool _isProfileEditorVisible;

    [ObservableProperty]
    private string _quickConnectionString = string.Empty;

    [ObservableProperty]
    private string _newProfileName = string.Empty;

    [ObservableProperty]
    private string _newProfileConnectionString = "mongodb://localhost:27017";

    [ObservableProperty]
    private string _newProfileDatabase = string.Empty;

    [ObservableProperty]
    private string _newProfileUsername = string.Empty;

    [ObservableProperty]
    private string _newProfilePassword = string.Empty;

    [ObservableProperty]
    private string _newProfileEnvironment = string.Empty;

    [ObservableProperty]
    private string _newProfileColor = string.Empty;

    [ObservableProperty]
    private string _newProfileTags = string.Empty;

    [ObservableProperty]
    private string _newProfileFolder = string.Empty;

    [ObservableProperty]
    private bool _newProfileIsReadOnly;

    [ObservableProperty]
    private bool _newProfileIsFavorite;

    // No UI and no consumer since the per-tab assistant was removed (ADR-055): editing a profile carries its persisted
    // value through unchanged; new profiles keep the historical default.
    [ObservableProperty]
    private bool _newProfileLocalAiContextEnabled = true;

    [RelayCommand]
    private async Task LoadProfilesAsync()
    {
        await RunAsync(async cancellationToken =>
        {
            var profiles = await _workspace.GetProfilesAsync(cancellationToken);
            Profiles.Clear();

            foreach (var profile in profiles)
            {
                Profiles.Add(profile);
            }

            SelectedProfile ??= Profiles.FirstOrDefault();
            StatusMessage = F("profilesLoaded", Profiles.Count);
        });
    }

    [RelayCommand]
    private void ShowProfileEditor()
    {
        NewProfileUsername = string.Empty;
        NewProfilePassword = string.Empty;
        _editingProfileId = null;
        ProfileEditorSourceId = null;
        NewProfileName = string.Empty;
        NewProfileConnectionString = "mongodb://localhost:27017";
        NewProfileDatabase = string.Empty;
        NewProfileEnvironment = string.Empty;
        NewProfileColor = string.Empty;
        NewProfileTags = string.Empty;
        NewProfileFolder = string.Empty;
        NewProfileIsReadOnly = false;
        NewProfileIsFavorite = false;
        NewProfileLocalAiContextEnabled = true;
        IsProfileEditorVisible = true;
    }

    [RelayCommand]
    private void StartProfileFromConnectionString()
    {
        NewProfileUsername = string.Empty;
        NewProfilePassword = string.Empty;
        try
        {
            var draft = ConnectionProfileDraft.FromConnectionString(QuickConnectionString);
            _editingProfileId = null;
            ProfileEditorSourceId = null;
            NewProfileName = draft.SuggestedName;
            NewProfileConnectionString = draft.ConnectionString;
            NewProfileDatabase = draft.DefaultDatabase ?? string.Empty;
            NewProfileEnvironment = string.Empty;
            NewProfileColor = string.Empty;
            NewProfileTags = string.Empty;
            NewProfileFolder = string.Empty;
            NewProfileIsReadOnly = false;
            NewProfileIsFavorite = false;
            NewProfileLocalAiContextEnabled = true;
            QuickConnectionString = string.Empty;
            IsProfileEditorVisible = true;
            StatusMessage = T("profileFromUri");
        }
        catch (ArgumentException exception)
        {
            SetError(DesktopOperationErrorMessages.Describe(exception));
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedProfile))]
    private void EditSelectedProfile()
    {
        NewProfileUsername = string.Empty;
        NewProfilePassword = string.Empty;
        if (SelectedProfile is null)
        {
            return;
        }

        _editingProfileId = SelectedProfile.Id;
        ProfileEditorSourceId = SelectedProfile.Id;
        NewProfileName = SelectedProfile.Name;
        NewProfileConnectionString = SelectedProfile.ConnectionString;
        NewProfileDatabase = SelectedProfile.DefaultDatabase ?? string.Empty;
        NewProfileEnvironment = SelectedProfile.Environment ?? string.Empty;
        NewProfileColor = SelectedProfile.Color ?? string.Empty;
        NewProfileTags = SelectedProfile.Tags ?? string.Empty;
        NewProfileFolder = SelectedProfile.Folder ?? string.Empty;
        NewProfileIsReadOnly = SelectedProfile.IsReadOnly;
        NewProfileIsFavorite = SelectedProfile.IsFavorite;
        NewProfileLocalAiContextEnabled = SelectedProfile.LocalAiContextEnabled;
        IsProfileEditorVisible = true;
    }

    [RelayCommand(CanExecute = nameof(HasSelectedProfile))]
    private void DuplicateSelectedProfile()
    {
        NewProfileUsername = string.Empty;
        NewProfilePassword = string.Empty;
        if (SelectedProfile is null)
        {
            return;
        }

        var copy = SelectedProfile.Duplicate($"{SelectedProfile.Name} - cópia");
        _editingProfileId = null;
        ProfileEditorSourceId = SelectedProfile.Id;
        NewProfileName = copy.Name;
        NewProfileConnectionString = copy.ConnectionString;
        NewProfileDatabase = copy.DefaultDatabase ?? string.Empty;
        NewProfileEnvironment = copy.Environment ?? string.Empty;
        NewProfileColor = copy.Color ?? string.Empty;
        NewProfileTags = copy.Tags ?? string.Empty;
        NewProfileFolder = copy.Folder ?? string.Empty;
        NewProfileIsReadOnly = copy.IsReadOnly;
        NewProfileIsFavorite = copy.IsFavorite;
        NewProfileLocalAiContextEnabled = copy.LocalAiContextEnabled;
        IsProfileEditorVisible = true;
        StatusMessage = T("duplicateProfileHint");
    }

    [RelayCommand]
    private void HideProfileEditor()
    {
        NewProfileUsername = string.Empty;
        NewProfilePassword = string.Empty;
        _editingProfileId = null;
        IsProfileEditorVisible = false;
    }

    [RelayCommand(CanExecute = nameof(HasSelectedProfile))]
    private async Task DeleteSelectedProfileAsync()
    {
        if (SelectedProfile is null)
        {
            return;
        }

        var profile = SelectedProfile;
        if (!await RunAsync(cancellationToken => _workspace.DeleteProfileAsync(profile.Id, cancellationToken)))
        {
            return;
        }

        Profiles.Remove(profile);
        SelectedProfile = Profiles.FirstOrDefault();
        StatusMessage = F("profileRemoved", profile.Name);
    }

    [RelayCommand]
    private async Task SaveProfileAsync()
    {
        try
        {
            var editingId = _editingProfileId;
            var draft = new ProfileDraft(NewProfileName, NewProfileConnectionString,
                NewProfileDatabase, NewProfileUsername, NewProfilePassword, NewProfileIsReadOnly, NewProfileIsFavorite,
                NewProfileEnvironment, NewProfileColor, NewProfileTags, NewProfileFolder, NewProfileLocalAiContextEnabled);
            var source = Profiles.FirstOrDefault(existing => existing.Id == ProfileEditorSourceId);
            var profile = WorkspaceProfileEditor.Prepare(draft, source, editingId);

            ConnectionProfile? savedProfile = null;
            var cleanupPending = false;
            if (!await RunAsync(async cancellationToken =>
            {
                (savedProfile, cleanupPending) = await _profileEditor.SaveAsync(profile, cancellationToken);
            }))
            {
                return;
            }
            // The repository returns the redacted URI and the versioned OS-store reference.
            profile = savedProfile!;

            if (editingId is null)
            {
                Profiles.Add(profile);
            }
            else
            {
                var existingIndex = Profiles.IndexOf(Profiles.First(existing => existing.Id == editingId.Value));
                Profiles[existingIndex] = profile;
            }

            SelectedProfile = profile;
            string? preferenceError = null;
            if (ProfileSaved is { } saved)
            {
                try { await saved(profile); }
                catch (Exception exception) { preferenceError = DesktopOperationErrorMessages.Describe(exception); }
            }
            NewProfileName = string.Empty;
            NewProfileConnectionString = "mongodb://localhost:27017";
            NewProfileDatabase = string.Empty;
            NewProfileUsername = string.Empty;
            NewProfilePassword = string.Empty;
            NewProfileEnvironment = string.Empty;
            NewProfileColor = string.Empty;
            NewProfileTags = string.Empty;
            NewProfileFolder = string.Empty;
            NewProfileIsReadOnly = false;
            NewProfileIsFavorite = false;
            NewProfileLocalAiContextEnabled = true;
            _editingProfileId = null;
            IsProfileEditorVisible = false;
            StatusMessage = (editingId is null ? T("profileSaved") : T("profileUpdated"))
                + (preferenceError is null ? string.Empty : " " + F("uuidPreferenceNotSaved", preferenceError))
                + (cleanupPending ? " " + T("profileCredentialCleanupPending") : string.Empty);
        }
        catch (ArgumentException exception)
        {
            SetError(DesktopOperationErrorMessages.Describe(exception));
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelectedProfile))]
    private async Task TestSelectedConnectionAsync()
    {
        if (SelectedProfile is null)
        {
            return;
        }

        await RunAsync(async cancellationToken =>
        {
            var result = await _workspace.TestConnectionAsync(SelectedProfile, cancellationToken);
            if (result.IsSuccess)
            {
                var connectedProfile = SelectedProfile.MarkConnected();
                await _workspace.SaveProfileAsync(connectedProfile, cancellationToken);
                var profileIndex = Profiles.IndexOf(SelectedProfile);
                if (profileIndex >= 0)
                {
                    Profiles[profileIndex] = connectedProfile;
                }

                var selectedDatabase = SelectedDatabase;
                var selectedCollection = SelectedCollection;
                SelectedProfile = connectedProfile;
                SelectedDatabase = selectedDatabase;
                SelectedCollection = selectedCollection;
            }

            StatusMessage = result.IsSuccess
                ? F("connectedToMongo", result.ServerVersion ?? T("versionUnknown"), result.Duration.TotalMilliseconds.ToString("F0", CultureInfo.InvariantCulture))
                : F("connectionFailure", result.Message);
        });
    }

    #endregion

    #region Query

    private IReadOnlyList<string> _lastQueryDocuments = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ExecuteQueryCommand))]
    private string _queryFilter = "{}";

    [ObservableProperty]
    private string _queryProjection = string.Empty;

    [ObservableProperty]
    private string _querySort = string.Empty;

    [ObservableProperty]
    private decimal? _queryLimit = 100;

    [ObservableProperty]
    private decimal? _querySkip;

    [ObservableProperty]
    private string _queryHint = string.Empty;

    [ObservableProperty]
    private string _queryComment = string.Empty;

    [ObservableProperty]
    private decimal? _queryBatchSize;

    [ObservableProperty]
    private string _queryCollation = string.Empty;

    [ObservableProperty]
    private decimal? _queryMaxTimeMs;

    [ObservableProperty]
    private string _queryResults = T("queryInitialResults");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanExportQueryResults))]
    [NotifyCanExecuteChangedFor(nameof(ExportQueryResultsCommand))]
    private string _queryExportPath = string.Empty;

    [ObservableProperty]
    private string _countResults = T("exactCountNote");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanGetDistinctValues))]
    [NotifyCanExecuteChangedFor(nameof(GetDistinctValuesCommand))]
    private string _distinctField = string.Empty;

    [ObservableProperty]
    private decimal? _distinctMaximumValues = 1_000;

    [ObservableProperty]
    private string _distinctResults = T("distinctInitial");

    [ObservableProperty]
    private string _explainResults = T("explainInitial");

    public bool CanExportQueryResults => _lastQueryDocuments.Count > 0 && !string.IsNullOrWhiteSpace(QueryExportPath);

    public bool CanGetDistinctValues => CanExecuteQuery && !string.IsNullOrWhiteSpace(DistinctField);

    partial void OnQueryFilterChanged(string value)
    {
        ExecuteQueryCommand.NotifyCanExecuteChanged();
        QuerySuggestions.Clear();
        SelectedQuerySuggestion = null;
    }

    [RelayCommand]
    private void ShowAllDocuments()
    {
        QueryFilter = "{}";
        QuerySkip = 0;
        StatusMessage = T("filterReset");
    }

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private async Task ExecuteQueryAsync()
    {
        var profile = SelectedProfile;
        if (profile is null || string.IsNullOrWhiteSpace(SelectedDatabase) || string.IsNullOrWhiteSpace(SelectedCollection))
        {
            return;
        }

        await RunAsync(async cancellationToken =>
        {
            var query = WorkspaceQueryTools.CreateQuery(SelectedDatabase, SelectedCollection, QueryFilter, QueryProjection,
                QuerySort, QueryLimit, QuerySkip, QueryHint, QueryMaxTimeMs, QueryComment, QueryBatchSize, QueryCollation);
            var result = await _workspace.QueryAsync(profile, query, cancellationToken);
            QueryResults = result.Documents.Count == 0
                ? T("noDocumentsFound")
                : string.Join(Environment.NewLine + Environment.NewLine, result.Documents);
            _lastQueryDocuments = result.Documents;
            ExportQueryResultsCommand.NotifyCanExecuteChanged();
            _knownFields.UnionWith(MqlAutocompleteService.InferFieldPaths(result.Documents));
            if (QueryHistoryEnabled)
            {
                var historyEntry = QueryHistoryEntry.Create(profile.Id, query);
                await _workspace.SaveQueryHistoryAsync(historyEntry, cancellationToken);
                QueryHistory.Insert(0, historyEntry);
                while (QueryHistory.Count > 50)
                {
                    QueryHistory.RemoveAt(QueryHistory.Count - 1);
                }
            }
            StatusMessage = F("queryReturned", result.Documents.Count, result.Duration.TotalMilliseconds.ToString("F0", CultureInfo.InvariantCulture)) + (result.IsTruncated ? T("limitReached") : string.Empty);
        });
    }

    [RelayCommand(CanExecute = nameof(CanExportQueryResults))]
    private async Task ExportQueryResultsAsync()
    {
        try
        {
            await _queryTools.ExportAsync(QueryExportPath, nameof(QueryExportPath), _lastQueryDocuments);
            StatusMessage = F("exportedExtendedJson", _lastQueryDocuments.Count);
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or UnauthorizedAccessException)
        {
            SetError(DesktopOperationErrorMessages.Describe(exception));
        }
    }

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private Task CountExactDocumentsAsync() => CountDocumentsAsync(useEstimatedCount: false);

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private Task CountEstimatedDocumentsAsync() => CountDocumentsAsync(useEstimatedCount: true);

    private async Task CountDocumentsAsync(bool useEstimatedCount)
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var collection))
        {
            return;
        }

        await RunAsync(async cancellationToken =>
        {
            (CountResults, StatusMessage) = await _queryTools.CountAsync(
                profile, database, collection, QueryFilter, useEstimatedCount, QueryMaxTimeMs, cancellationToken);
        });
    }

    [RelayCommand(CanExecute = nameof(CanGetDistinctValues))]
    private async Task GetDistinctValuesAsync()
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var collection))
        {
            return;
        }

        await RunAsync(async cancellationToken =>
        {
            (DistinctResults, StatusMessage) = await _queryTools.GetDistinctValuesAsync(
                profile, database, collection, DistinctField, QueryFilter, DistinctMaximumValues, QueryMaxTimeMs, cancellationToken);
        });
    }

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private async Task ExplainQueryAsync()
    {
        if (SelectedProfile is null || string.IsNullOrWhiteSpace(SelectedDatabase) || string.IsNullOrWhiteSpace(SelectedCollection))
        {
            return;
        }

        await RunAsync(async cancellationToken =>
        {
            var query = WorkspaceQueryTools.CreateQuery(SelectedDatabase, SelectedCollection, QueryFilter, QueryProjection,
                QuerySort, QueryLimit, QuerySkip, QueryHint, QueryMaxTimeMs, QueryComment, QueryBatchSize, QueryCollation);
            ExplainResults = await _workspace.ExplainAsync(SelectedProfile, query, cancellationToken);
            StatusMessage = T("explainLoaded");
        });
    }

    #endregion

    #region QueryHistory

    public ObservableCollection<QueryHistoryEntry> QueryHistory { get; } = [];

    public ObservableCollection<SavedQuery> SavedQueries { get; } = [];

    [ObservableProperty]
    private QueryHistoryEntry? _selectedQueryHistory;

    [ObservableProperty]
    private bool _queryHistoryEnabled = true;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(DeleteSavedQueryCommand))]
    private SavedQuery? _selectedSavedQuery;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSaveSavedQuery))]
    [NotifyCanExecuteChangedFor(nameof(SaveSavedQueryCommand))]
    private string _savedQueryName = string.Empty;

    [ObservableProperty]
    private bool _savedQueryIsFavorite;

    public bool CanSaveSavedQuery => CanExecuteQuery && !string.IsNullOrWhiteSpace(SavedQueryName);

    public bool CanDeleteSavedQuery => SelectedSavedQuery is not null;

    partial void OnSelectedQueryHistoryChanged(QueryHistoryEntry? value)
    {
        if (value is null)
        {
            return;
        }

        var query = value.ToQuery();
        SelectedDatabase = query.Database;
        SelectedCollection = query.Collection;
        QueryFilter = query.FilterJson;
        QueryProjection = query.ProjectionJson ?? string.Empty;
        QuerySort = query.SortJson ?? string.Empty;
        QueryHint = query.HintJson ?? string.Empty;
        QueryLimit = query.Limit;
        QuerySkip = query.Skip;
        QueryMaxTimeMs = query.MaxTimeMs;
        QueryComment = query.Comment ?? string.Empty;
        QueryBatchSize = query.BatchSize;
        QueryCollation = query.CollationJson ?? string.Empty;
        StatusMessage = T("queryLoadedHistory");
    }

    partial void OnQueryHistoryEnabledChanged(bool value)
    {
        if (!value)
        {
            SelectedQueryHistory = null;
            QueryHistory.Clear();
            return;
        }

        _ = LoadQueryHistoryAsync();
    }

    partial void OnSelectedSavedQueryChanged(SavedQuery? value)
    {
        if (value is null)
        {
            return;
        }

        var query = value.ToQuery();
        SavedQueryName = value.Name;
        SavedQueryIsFavorite = value.IsFavorite;
        SelectedDatabase = query.Database;
        SelectedCollection = query.Collection;
        QueryFilter = query.FilterJson;
        QueryProjection = query.ProjectionJson ?? string.Empty;
        QuerySort = query.SortJson ?? string.Empty;
        QueryHint = query.HintJson ?? string.Empty;
        QueryLimit = query.Limit;
        QuerySkip = query.Skip;
        QueryMaxTimeMs = query.MaxTimeMs;
        StatusMessage = T("savedQueryLoaded");
    }

    [RelayCommand]
    private async Task LoadQueryHistoryAsync()
    {
        if (!QueryHistoryEnabled)
        {
            QueryHistory.Clear();
            return;
        }

        await RunAsync(async cancellationToken =>
        {
            var entries = await _workspace.GetRecentQueryHistoryAsync(SelectedProfile?.Id, cancellationToken: cancellationToken);
            QueryHistory.Clear();
            foreach (var entry in entries)
            {
                QueryHistory.Add(entry);
            }
        });
    }

    [RelayCommand]
    private async Task LoadSavedQueriesAsync()
    {
        await RunAsync(async cancellationToken =>
        {
            var queries = await _workspace.GetSavedQueriesAsync(SelectedProfile?.Id, cancellationToken);
            SavedQueries.Clear();
            foreach (var query in queries)
            {
                SavedQueries.Add(query);
            }
        });
    }

    [RelayCommand(CanExecute = nameof(CanSaveSavedQuery))]
    private async Task SaveSavedQueryAsync()
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var collection))
        {
            return;
        }

        SavedQuery? saved = null;
        if (!await RunAsync(async cancellationToken =>
        {
            var query = new MongoQuery(
                database,
                collection,
                QueryFilter,
                string.IsNullOrWhiteSpace(QueryProjection) ? null : QueryProjection,
                string.IsNullOrWhiteSpace(QuerySort) ? null : QuerySort,
                decimal.ToInt32(QueryLimit ?? 100),
                decimal.ToInt32(QuerySkip ?? 0),
                string.IsNullOrWhiteSpace(QueryHint) ? null : QueryHint,
                QueryMaxTimeMs is null ? null : decimal.ToInt32(QueryMaxTimeMs.Value));
            saved = SelectedSavedQuery is null
                ? SavedQuery.Create(SavedQueryName, profile.Id, query, SavedQueryIsFavorite)
                : new SavedQuery(SelectedSavedQuery.Id, SavedQueryName.Trim(), profile.Id, query.Database, query.Collection, query.FilterJson, query.ProjectionJson, query.SortJson, query.HintJson, query.Limit, query.Skip, query.MaxTimeMs, SavedQueryIsFavorite, DateTimeOffset.UtcNow).Validate();
            await _workspace.SaveSavedQueryAsync(saved, cancellationToken);
        }))
        {
            return;
        }

        await LoadSavedQueriesAsync();
        SelectedSavedQuery = SavedQueries.FirstOrDefault(item => item.Id == saved!.Id);
        StatusMessage = T("savedQueryStored");
    }

    [RelayCommand(CanExecute = nameof(CanDeleteSavedQuery))]
    private async Task DeleteSavedQueryAsync()
    {
        if (SelectedSavedQuery is null)
        {
            return;
        }

        var query = SelectedSavedQuery;
        if (!await RunAsync(cancellationToken => _workspace.DeleteSavedQueryAsync(query.Id, cancellationToken)))
        {
            return;
        }

        SelectedSavedQuery = null;
        SavedQueryName = string.Empty;
        SavedQueryIsFavorite = false;
        await LoadSavedQueriesAsync();
        StatusMessage = F("savedQueryRemoved", query.Name);
    }

    [RelayCommand]
    private void NewSavedQuery()
    {
        SelectedSavedQuery = null;
        SavedQueryName = string.Empty;
        SavedQueryIsFavorite = false;
        StatusMessage = T("savedQueryNameHint");
    }

    #endregion

    #region SchemaAutocomplete

    [ObservableProperty]
    private decimal? _schemaSampleMaximumDocuments = 200;

    [ObservableProperty]
    private string _autocompleteSuggestions = string.Empty;

    public ObservableCollection<MqlSuggestion> QuerySuggestions { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ApplyQuerySuggestionCommand))]
    private MqlSuggestion? _selectedQuerySuggestion;

    [RelayCommand]
    private void SuggestMql()
    {
        QuerySuggestions.Clear();
        SelectedQuerySuggestion = null;
        AutocompleteSuggestions = T("suggestMqlHint");
    }

    private bool CanApplyQuerySuggestion() => SelectedQuerySuggestion is not null;

    [RelayCommand(CanExecute = nameof(CanApplyQuerySuggestion))]
    private void ApplyQuerySuggestion()
    {
        StatusMessage = T("applyMqlHint");
    }

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private async Task SampleSchemaFieldsAsync()
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var collection))
        {
            return;
        }

        var maximum = decimal.ToInt32(Math.Clamp(decimal.Truncate(SchemaSampleMaximumDocuments ?? 200), 1, 200));
        await RunAsync(async cancellationToken =>
        {
            var sample = await _workspace.QueryAsync(profile, new MongoQuery(database, collection, Limit: maximum, MaxTimeMs: 2_000), cancellationToken);
            if (!IsOriginalCollectionContext(profile, database, collection))
            {
                return;
            }

            _knownFields.Clear();
            _knownFields.UnionWith(MqlAutocompleteService.InferFieldPaths(sample.Documents));
            AutocompleteSuggestions = _knownFields.Count == 0
                ? T("noSuggestableFields")
                : F("fieldsInferred", _knownFields.Count, sample.Documents.Count);
            StatusMessage = F("schemaSampleLoaded", sample.Documents.Count, _knownFields.Count);
        });
    }

    [RelayCommand(CanExecute = nameof(CanExecuteQuery))]
    private async Task InferCollectionValidatorAsync()
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var collection))
        {
            return;
        }

        var maximum = decimal.ToInt32(Math.Clamp(decimal.Truncate(SchemaSampleMaximumDocuments ?? 200), 1, 200));
        await RunAsync(async cancellationToken =>
        {
            var sample = await _workspace.QueryAsync(profile, new MongoQuery(database, collection, Limit: maximum, MaxTimeMs: 2_000), cancellationToken);
            if (!IsOriginalCollectionContext(profile, database, collection))
            {
                return;
            }

            CollectionValidatorJson = MqlAutocompleteService.InferJsonSchema(sample.Documents);
            StatusMessage = F("validatorInferred", sample.Documents.Count);
        });
    }

    #endregion

    #region ServerAdmin

    [ObservableProperty]
    private string _operationCommentFilter = string.Empty;

    [ObservableProperty]
    private string _administrationResults = T("adminInitial");

    [RelayCommand(CanExecute = nameof(HasSelectedProfile))]
    private async Task LoadServerStatusAsync()
    {
        if (SelectedProfile is null)
        {
            return;
        }

        await RunAsync(async cancellationToken =>
        {
            AdministrationResults = await _workspace.GetServerStatusAsync(SelectedProfile, cancellationToken);
            StatusMessage = T("serverStatusLoaded");
        });
    }

    [RelayCommand(CanExecute = nameof(HasSelectedProfile))]
    private async Task LoadCurrentOperationsAsync()
    {
        var profile = SelectedProfile;
        if (profile is null)
        {
            return;
        }

        var commentFilter = OperationCommentFilter;
        if (commentFilter.Length > 256)
        {
            SetError(T("activityCommentTooLong"));
            return;
        }

        if (!_serverDiagnostics.TryBeginRefresh(profile.Id, out var remaining))
        {
            StatusMessage = F("activityRefreshWait", Math.Ceiling(remaining.TotalSeconds));
            return;
        }

        await RunAsync(async cancellationToken =>
        {
            var activity = await _serverDiagnostics.ReadActivityAsync(profile, cancellationToken);
            if (activity.ErrorKey is { } error)
            {
                if (ReferenceEquals(SelectedProfile, profile)) AdministrationResults = T(error);
                return;
            }

            if (!ReferenceEquals(SelectedProfile, profile)
                || !string.Equals(commentFilter, OperationCommentFilter, StringComparison.Ordinal))
            {
                return;
            }

            AdministrationResults = WorkspaceServerDiagnostics.FormatCurrentActivity(activity.Snapshot!, commentFilter, DateTimeOffset.UtcNow);
            StatusMessage = T("currentOperationsLoaded");
        });
    }

    [RelayCommand(CanExecute = nameof(HasSelectedProfile))]
    private async Task LoadTopologyAsync()
    {
        if (SelectedProfile is null)
        {
            return;
        }

        await RunAsync(async cancellationToken =>
        {
            AdministrationResults = await _workspace.GetTopologyAsync(SelectedProfile, cancellationToken);
            StatusMessage = T("topologyLoaded");
        });
    }

    #endregion

    #region StandaloneImport

    [ObservableProperty] private string _standaloneSourceFile = string.Empty;
    [ObservableProperty] private string _standaloneTargetCollection = string.Empty;
    [ObservableProperty] private bool _standaloneUseCsv;
    [ObservableProperty] private bool _standaloneUseJsonArray;
    [ObservableProperty] private bool _standaloneUseUpsert;
    [ObservableProperty] private string _standaloneMappingJson =
        "[{\"SourceColumn\":\"id\",\"TargetField\":\"_id\",\"Type\":\"ObjectId\"}]";
    [ObservableProperty] private string _standaloneConfirmation = string.Empty;
    [ObservableProperty] private string _standalonePreviewText = string.Empty;
    [ObservableProperty] private string _standaloneImportResults = string.Empty;
    private StandalonePreviewSnapshot? _standaloneSnapshot;

    public bool CanPreviewStandaloneImport => SelectedProfile is { IsReadOnly: false }
        && !string.IsNullOrWhiteSpace(SelectedDatabase)
        && !string.IsNullOrWhiteSpace(StandaloneSourceFile)
        && !string.IsNullOrWhiteSpace(StandaloneTargetCollection);

    public bool CanImportStandalone => CanPreviewStandaloneImport
        && _standaloneSnapshot is { } snapshot
        && IsStandaloneSnapshotCurrent(snapshot)
        && string.Equals(StandaloneConfirmation, snapshot.Database, StringComparison.Ordinal)
        && (SelectedImportCheckpoint is null || IsRecoveryVerified(ImportCheckpointKind.StandaloneFile));

    partial void OnStandaloneSourceFileChanged(string value) => InvalidateStandalonePreview();
    partial void OnStandaloneTargetCollectionChanged(string value) => InvalidateStandalonePreview();
    partial void OnStandaloneUseCsvChanged(bool value)
    {
        if (value) StandaloneUseJsonArray = false;
        InvalidateStandalonePreview();
    }

    partial void OnStandaloneUseJsonArrayChanged(bool value)
    {
        if (value) StandaloneUseCsv = false;
        InvalidateStandalonePreview();
    }
    partial void OnStandaloneUseUpsertChanged(bool value) => InvalidateStandalonePreview();
    partial void OnStandaloneMappingJsonChanged(string value) => InvalidateStandalonePreview();
    partial void OnStandaloneConfirmationChanged(string value) => NotifyStandaloneImportState();

    private void NotifyStandaloneImportTargetChanged()
    {
        ClearImportRecoveryForTargetChange();
        InvalidateStandalonePreview();
    }

    private void InvalidateStandalonePreview()
    {
        _standaloneSnapshot = null;
        StandalonePreviewText = string.Empty;
        StandaloneConfirmation = string.Empty;
        InvalidateImportRecoveryVerification();
        NotifyStandaloneImportState();
    }

    private void NotifyStandaloneImportState()
    {
        OnPropertyChanged(nameof(CanPreviewStandaloneImport));
        OnPropertyChanged(nameof(CanImportStandalone));
        PreviewStandaloneImportCommand.NotifyCanExecuteChanged();
        ImportStandaloneCommand.NotifyCanExecuteChanged();
    }

    private bool IsStandaloneSnapshotCurrent(StandalonePreviewSnapshot snapshot) =>
        ReferenceEquals(snapshot.Profile, SelectedProfile)
        && snapshot.GenerationId == SelectedProfile?.SourceGenerationId
        && string.Equals(snapshot.Database, SelectedDatabase, StringComparison.Ordinal)
        && string.Equals(snapshot.Collection, StandaloneTargetCollection.Trim(), StringComparison.Ordinal)
        && string.Equals(snapshot.SourceFile, StandaloneSourceFile.Trim(), StringComparison.Ordinal)
        && string.Equals(snapshot.MappingJson, StandaloneMappingJson, StringComparison.Ordinal)
        && snapshot.UseCsv == StandaloneUseCsv
        && snapshot.UseJsonArray == StandaloneUseJsonArray
        && snapshot.Policy == (StandaloneUseUpsert ? DatabaseImportDuplicatePolicy.Upsert : DatabaseImportDuplicatePolicy.Reject);

    [RelayCommand(CanExecute = nameof(CanPreviewStandaloneImport))]
    private async Task PreviewStandaloneImportAsync()
    {
        if (SelectedProfile is not { IsReadOnly: false } profile || SelectedDatabase is not { } database) return;
        var source = StandaloneSourceFile.Trim();
        var collection = StandaloneTargetCollection.Trim();
        var mapping = StandaloneMappingJson;
        var useCsv = StandaloneUseCsv;
        var useJsonArray = StandaloneUseJsonArray;
        var policy = StandaloneUseUpsert ? DatabaseImportDuplicatePolicy.Upsert : DatabaseImportDuplicatePolicy.Reject;
        TransferImportSchema schema;
        try { schema = WorkspaceTransferTools.BuildStandaloneSchema(mapping, useCsv, useJsonArray, nameof(StandaloneMappingJson)); }
        catch (ArgumentException) { StandalonePreviewText = T("standaloneMappingInvalid"); return; }

        await RunAsync(async cancellationToken =>
        {
            var preview = await _workspace.PreviewStandaloneImportAsync(source, schema, cancellationToken);
            var snapshot = new StandalonePreviewSnapshot(profile, profile.SourceGenerationId, database,
                collection, source, schema, mapping, useCsv, useJsonArray, policy);
            if (!IsStandaloneSnapshotCurrent(snapshot)) return;
            _standaloneSnapshot = snapshot;
            StandalonePreviewText = WorkspaceTransferTools.FormatStandalonePreview(preview, source, database, collection, useCsv, useJsonArray, policy);
            NotifyStandaloneImportState();
        });
    }

    [RelayCommand(CanExecute = nameof(CanImportStandalone))]
    private async Task ImportStandaloneAsync()
    {
        if (!CanImportStandalone || _standaloneSnapshot is not { } snapshot) return;
        var request = new StandaloneImportRequest(snapshot.SourceFile, snapshot.Database, snapshot.Collection,
            snapshot.Schema, snapshot.Policy, StandaloneConfirmation)
        {
            RestartCheckpointId = IsRecoveryVerified(ImportCheckpointKind.StandaloneFile)
                ? SelectedImportCheckpoint?.Checkpoint.Id : null,
            Progress = new Progress<DatabaseImportProgress>(progress =>
            {
                if (!IsStandaloneSnapshotCurrent(snapshot)) return;
                StandaloneImportResults = WorkspaceTransferTools.FormatStandaloneProgress(progress);
            })
        }.Validate();
        if (request.RestartCheckpointId is not null) InvalidateImportRecoveryVerification();

        if (!await RunAsync(async cancellationToken =>
            {
                var result = await _workspace.ImportStandaloneAsync(snapshot.Profile, request, cancellationToken);
                if (request.RestartCheckpointId is { } completedCheckpoint
                    && ReferenceEquals(snapshot.Profile, SelectedProfile)
                    && snapshot.GenerationId == SelectedProfile?.SourceGenerationId
                    && string.Equals(snapshot.Database, SelectedDatabase, StringComparison.Ordinal))
                {
                    if (ReferenceEquals(snapshot, _standaloneSnapshot)) StandaloneConfirmation = string.Empty;
                    RemoveCompletedImportCheckpoint(completedCheckpoint);
                }
                if (!IsStandaloneSnapshotCurrent(snapshot)) return;
                StandaloneImportResults = F("standaloneImportDone", result.DocumentCount, result.TargetCollection);
                StatusMessage = F("databaseImported", result.DocumentCount);
            })) return;

        if (IsStandaloneSnapshotCurrent(snapshot))
            await LoadCollectionsAsync(snapshot.Database);
    }

    #endregion

    #region ViewMaterialization

    private ViewMaterializationPreview? _viewMaterializationPreview;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanMaterializeView))]
    [NotifyCanExecuteChangedFor(nameof(MaterializeViewCommand))]
    private string _materializationDestination = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanMaterializeView))]
    [NotifyCanExecuteChangedFor(nameof(MaterializeViewCommand))]
    private string _materializationPipeline = "[]";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanMaterializeView))]
    [NotifyCanExecuteChangedFor(nameof(MaterializeViewCommand))]
    private string _materializationConfirmation = string.Empty;

    [ObservableProperty]
    private string _materializationPreviewText = string.Empty;

    public bool CanMaterializeView => SelectedProfile is { IsReadOnly: false }
        && TryGetCollectionContext(out var profile, out var database, out var view)
        && _viewMaterializationPreview is { } preview
        && preview.Matches(profile, database, view, MaterializationDestination, MaterializationPipeline)
        && string.Equals(MaterializationDestination, MaterializationConfirmation.Trim(), StringComparison.Ordinal);

    [RelayCommand]
    private async Task PreviewViewMaterializationAsync()
    {
        if (!TryGetCollectionContext(out var profile, out var database, out var view)
            || string.IsNullOrWhiteSpace(MaterializationDestination)
            || string.Equals(view, MaterializationDestination, StringComparison.Ordinal))
        {
            SetError(T("materializationTargetRequired"));
            return;
        }

        var destination = MaterializationDestination;
        var pipeline = MaterializationPipeline;
        _viewMaterializationPreview = null;
        MaterializationPreviewText = string.Empty;
        OnPropertyChanged(nameof(CanMaterializeView));
        MaterializeViewCommand.NotifyCanExecuteChanged();

        string? viewDefinition = null;
        string? destinationDefinition = null;
        string? destinationCount = null;
        if (!await RunAsync(async cancellationToken =>
            {
                (viewDefinition, destinationDefinition, destinationCount) = await _collectionPreviews.ReadMaterializationAsync(
                    profile, database, view, destination, cancellationToken);
            }))
        {
            return;
        }

        if (!IsOriginalCollectionContext(profile, database, view)
            || !string.Equals(destination, MaterializationDestination, StringComparison.Ordinal)
            || !string.Equals(pipeline, MaterializationPipeline, StringComparison.Ordinal))
        {
            return;
        }

        if (!IsExpectedNamespaceType(viewDefinition!, "view"))
        {
            SetError(T("selectedNamespaceIsNotView"));
            return;
        }

        if (destinationDefinition != "{}" && !IsExpectedNamespaceType(destinationDefinition!, "collection"))
        {
            SetError(T("materializationUnsupportedDestination"));
            return;
        }

        try
        {
            new ViewMaterializationRequest(
                database, view, destination, pipeline, destination, viewDefinition!, destinationDefinition!).Validate();
        }
        catch (ArgumentException exception)
        {
            SetError(exception.Message);
            return;
        }

        _viewMaterializationPreview = new ViewMaterializationPreview(
            profile, database, view, destination, pipeline, viewDefinition!, destinationDefinition!);
        MaterializationPreviewText = (destinationDefinition == "{}"
            ? F("materializationNewDestinationPreview", destination)
            : F("materializationExistingDestinationPreview", destination))
            + (destinationDefinition == "{}" ? string.Empty : Environment.NewLine
                + (destinationCount is null
                    ? T("materializationCountUnavailable")
                    : F("materializationDestinationCount", destinationCount)))
            + Environment.NewLine + T("materializationRaceWarning")
            + Environment.NewLine + T("materializationSourceDefinition")
            + Environment.NewLine + viewDefinition
            + Environment.NewLine + T("materializationDestinationDefinition")
            + Environment.NewLine + destinationDefinition;
        OnPropertyChanged(nameof(CanMaterializeView));
        MaterializeViewCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanMaterializeView))]
    private async Task MaterializeViewAsync()
    {
        if (!CanMaterializeView
            || !TryGetCollectionContext(out var profile, out var database, out var view))
        {
            SetError(T("materializationPreviewRequired"));
            return;
        }

        var preview = _viewMaterializationPreview!;
        var request = new ViewMaterializationRequest(
            database,
            view,
            MaterializationDestination,
            MaterializationPipeline,
            MaterializationConfirmation,
            preview.ViewDefinitionJson,
            preview.DestinationDefinitionJson);
        ViewMaterializationResult? result = null;
        var submitted = false;
        var completed = await RunAsync(async cancellationToken =>
        {
            submitted = true;
            result = await _workspace.MaterializeViewAsync(profile, request, cancellationToken);
        });

        if (!completed)
        {
            if (submitted)
            {
                var effectMessage = T("materializationEffectUncertain");
                if (IsOriginalCollectionContext(profile, database, view))
                    StatusMessage = effectMessage;
                await RecordMaterializationAuditAsync(
                    "view.materialization.uncertain", profile, database, request.Destination,
                    T("materializationUncertainAudit"), effectMessage);
            }

            return;
        }

        _viewMaterializationPreview = null;
        MaterializationConfirmation = string.Empty;
        MaterializationPreviewText = string.Empty;
        OnPropertyChanged(nameof(CanMaterializeView));
        MaterializeViewCommand.NotifyCanExecuteChanged();
        var completedMessage = result!.ReplacedExisting
            ? F("materializationRefreshed", request.Destination)
            : F("materializationCreated", request.Destination);
        if (IsOriginalCollectionContext(profile, database, view))
            StatusMessage = completedMessage;
        await RecordMaterializationAuditAsync(
            "view.materialization", profile, database, request.Destination,
            T("materializationCompletedAudit"), completedMessage);
    }

    private async Task RecordMaterializationAuditAsync(
        string action,
        ConnectionProfile profile,
        string database,
        string destination,
        string summary,
        string effectMessage)
    {
        try
        {
            await _workspace.SaveAuditAsync(AuditEntry.Create(action, profile.Id, database, destination, summary));
        }
        catch (Exception exception)
        {
            StatusMessage = effectMessage + " " + F("auditNotRecorded", exception.Message);
        }
    }

    private static bool IsExpectedNamespaceType(string definitionJson, string expectedType)
    {
        try
        {
            using var json = JsonDocument.Parse(definitionJson);
            return json.RootElement.TryGetProperty("type", out var type)
                && string.Equals(type.GetString(), expectedType, StringComparison.Ordinal);
        }
        catch (JsonException)
        {
            return false;
        }
    }

    #endregion
}
