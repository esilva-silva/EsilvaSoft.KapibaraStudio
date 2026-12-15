using System.Collections.ObjectModel;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.SchemaLearning;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed partial class WorkspaceTabViewModel : ObservableObject, IDisposable
{
    private readonly WorkspaceService _workspace;
    private readonly WorkspaceTabHistory _history;
    public IApplicationOperationService Operations => _workspace.Operations;
    public Task ExportResultPageAsync(string path, IReadOnlyList<string> documents, bool csv, Action<int, int> progress, CancellationToken cancellationToken) =>
        _workspace.ExportResultPageAsync(path, documents, csv, progress, cancellationToken);
    public Task<string> FormatCodeAsync(string text, CancellationToken cancellationToken) => _workspace.FormatCodeAsync(text, cancellationToken);
    public Task<CodeValidationResult> ValidateCodeAsync(string text, bool aggregation, CancellationToken token) => _workspace.ValidateCodeAsync(text, aggregation, token);
    private CancellationTokenSource? _cancellation;
    private bool _disposed;
    private bool _startingExecution;
    private Guid _latestExecutionId;
    private bool _restoring;
    private CancellationTokenSource? _presentationCancellation;
    private string? _savedText = "";
    private readonly SemaphoreSlim _fileOperationGate = new(1, 1);
    public TextFileEncoding FileEncoding { get; private set; } = TextFileEncoding.Utf8;
    public bool FileHasBom { get; private set; }
    public TextFileRevision? FileRevision { get; private set; }
    private int _historyGeneration;
    private long _connectionRevision;
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid? MissingProfileId { get; private set; }
    public string? MissingTargetHost { get; private set; }
    public bool ContainsResultData { get; set; }
    public event EventHandler? DraftChanged;
    public IReadOnlyList<string> Modes { get; } = ["Console", "Texto"];
    public IReadOnlyList<string> SelectableModes => Modes;
    public string? LegacyMode { get; private set; }
    public bool HasLegacyRecovery => LegacyMode is not null && IsText;
    public string LegacyRecoveryNotice => F("legacyDraftRecovered", LegacyMode);
    [RelayCommand]
    private void AdaptLegacyInConsole()
    {
        if (HasLegacyRecovery && !IsRunning) Mode = "Console";
    }
    private static bool IsLegacyMode(string mode) => mode is "Script" or "Agregação";

    [ObservableProperty] private ConnectionProfile? _profile;
    [ObservableProperty] private bool _isConnected;
    [ObservableProperty] private string _database = "";
    [ObservableProperty] private string _collection = "";
    [ObservableProperty] private string _mode = "Console";
    [ObservableProperty] private string _text = "";
    [ObservableProperty] private string _inputJson = "{}";
    [ObservableProperty] private bool _persistInput;
    [ObservableProperty] private bool _historyEnabled = true;
    [ObservableProperty] private bool _scriptHistoryEnabled = true;
    [ObservableProperty] private string _filePath = "";
    [ObservableProperty] private bool _isDirty;
    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private string _results = "";
    [ObservableProperty] private string _messages = "";
    private string _errors = "";
    private OperationErrorDescription? _displayedOperationError;
    public string Errors
    {
        get => _errors;
        set
        {
            _displayedOperationError = null;
            SetProperty(ref _errors, value);
        }
    }
    [ObservableProperty] private string _status = "";
    [ObservableProperty] private string _metrics = "";
    [ObservableProperty] private int _resultTabIndex;
    [ObservableProperty] private double _codeFontSize = 14;
    [ObservableProperty] private string _projection = "";
    [ObservableProperty] private string _sort = "";
    [ObservableProperty] private int _limit = 100;
    [ObservableProperty] private int _skip;
    [ObservableProperty] private string _hint = "";
    [ObservableProperty] private string _comment = "";
    [ObservableProperty] private string _collation = "";
    [ObservableProperty] private int _batchSize = 100;
    [ObservableProperty] private int _maxTimeMs = 30000;

    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);
    private static string F(string key, params object?[] arguments) => LocalizationViewModel.Current.Format(key, arguments);
    private string? _statusKey = "statusReady";
    private string? _resultStateKey = "notExecuted";

    partial void OnStatusChanging(string value) => _statusKey = null;
    partial void OnResultsChanging(string value) => _resultStateKey = null;

    private void SetStatus(string key)
    {
        Status = T(key);
        _statusKey = key;
    }

    public string Title => (string.IsNullOrEmpty(FilePath) ? string.IsNullOrEmpty(Collection) ? Mode : Collection : Path.GetFileName(FilePath)) + (IsDirty ? " •" : "");
    public string Context => $"{Profile?.Name ?? T("noConnection")} › {(string.IsNullOrWhiteSpace(Database) ? T("chooseDatabase") : Database)}{(IsConsole || string.IsNullOrWhiteSpace(Collection) ? "" : " › " + Collection)}";
    public string AccessHint => Profile is not { } profile ? T("chooseConnectionForTab")
        : !IsConnected ? T("disconnectedOpenConnection")
        : T(profile.IsReadOnly ? "readOnlyPrefix" : "fixedTargetPrefix") +
          profile.GetRoutingLabel(T("tabRoutingAutomatic"), T("tabRoutingExplicitPrefix"), T("tabRoutingUriPrefix"));
    public bool IsText => Mode == "Texto";

    public bool IsQuery => Mode == "Consulta JSON";
    public double CodeLineHeight => CodeFontSize * 1.5;
    partial void OnCodeFontSizeChanged(double value) => OnPropertyChanged(nameof(CodeLineHeight));
    public bool CanEditContext => !IsRunning;
    public bool CanExecute => !_disposed && !_startingExecution && (IsConsole || IsQuery) && !IsRunning && IsConnected && Profile is not null && !string.IsNullOrWhiteSpace(Database) && !string.IsNullOrWhiteSpace(Text)
        && (IsConsole || !string.IsNullOrWhiteSpace(Collection));
    partial void OnProfileChanged(ConnectionProfile? value)
    {
        _connectionRevision++;
        if (value is not null) { MissingProfileId = value.Id; MissingTargetHost = value.TargetHost; }
        _historyGeneration++;
        History.Clear(); SavedQueries.Clear(); SelectedHistory = null; SelectedSavedQuery = null;
        InvalidateDestinationResults();
    }
    partial void OnIsConnectedChanged(bool value) => _connectionRevision++;
    partial void OnDatabaseChanged(string value) => InvalidateDestinationResults();
    partial void OnCollectionChanged(string value) => InvalidateDestinationResults();
    private void InvalidateDestinationResults()
    {
        if (IsRunning) return;
        LastAgentQueryExecution = null;
        _resultState.IsRenderable = false;
        ClearResults("notExecuted");
        Metrics = ""; Messages = ""; Errors = "";
        OnPropertyChanged(nameof(CanExport));
    }

    public WorkspaceTabViewModel(WorkspaceService workspace)
    {
        _workspace = workspace;
        _history = new WorkspaceTabHistory(workspace);
        SetResultState("notExecuted");
        SetStatus("statusReady");
        PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(Text) or nameof(InputJson) or nameof(PersistInput) or nameof(Database) or nameof(Collection) or nameof(Mode) or nameof(Profile) or nameof(FilePath) or nameof(Projection) or nameof(Sort) or nameof(Limit) or nameof(Skip) or nameof(Hint) or nameof(Comment) or nameof(Collation) or nameof(BatchSize) or nameof(MaxTimeMs) or nameof(HistoryEnabled) or nameof(ScriptHistoryEnabled))
            {
                if (!_restoring)
                {
                    IsDirty = e.PropertyName == nameof(Text) ? _savedText is null || Text != _savedText : IsDirty;
                    DraftChanged?.Invoke(this, EventArgs.Empty);
                }
                OnPropertyChanged(nameof(Context));
                OnPropertyChanged(nameof(IsQuery));
                OnPropertyChanged(nameof(IsConsole));
                OnPropertyChanged(nameof(IsText));
                OnPropertyChanged(nameof(HasLegacyRecovery));
            }
            if (e.PropertyName is nameof(Profile) or nameof(IsConnected)) OnPropertyChanged(nameof(AccessHint));
            if (e.PropertyName is nameof(IsDirty) or nameof(FilePath) or nameof(Collection) or nameof(Mode)) OnPropertyChanged(nameof(Title));
            if (e.PropertyName is nameof(IsRunning) or nameof(Text) or nameof(Profile) or nameof(IsConnected) or nameof(Database) or nameof(Collection) or nameof(Mode))
            {
                OnPropertyChanged(nameof(CanExecute));
                OnPropertyChanged(nameof(CanEditContext));
                OnPropertyChanged(nameof(CanExport));
                ExecuteCommand.NotifyCanExecuteChanged();

            }
        };
    }

    public void RefreshLanguage()
    {
        OnPropertyChanged(nameof(LegacyRecoveryNotice));
        OnPropertyChanged(nameof(Title));
        OnPropertyChanged(nameof(Context));
        OnPropertyChanged(nameof(AccessHint));
        OnPropertyChanged(nameof(CopyJsonHint));
        OnPropertyChanged(nameof(IsJsonResultView));
        OnPropertyChanged(nameof(IsTreeResultView));
        OnPropertyChanged(nameof(HasSelectedDocument));
        OnPropertyChanged(nameof(HasResultTree));
        if (_statusKey is { } status) SetStatus(status);
        if (_displayedOperationError is { } error)
            SetProperty(ref _errors, OperationErrorMessages.Render(error, LocalizationViewModel.Current.Resolve), nameof(Errors));
        if (_resultState.IsRenderable) RenderResults();
        else if (_resultStateKey is { } state) SetResultState(state);
    }

    [RelayCommand(CanExecute = nameof(CanExecute))]
    private async Task ExecuteAsync(string? selection)
    {
        if (!CanExecute || IsText) return;
        // Begin publishes Changed synchronously, so prepare the request before starting the operation.
        var text = string.IsNullOrEmpty(selection) ? Text : selection;
        var request = new WorkspaceTabExecutionRequest(Profile!, Mode, BuildQuery(text),
            HistoryEnabled && !ContainsResultData, UuidPolicy);
        var learningConsent = _workspace.SchemaLearning?.CaptureConsent();
        var profile = request.Profile;
        var query = request.Query;
        var database = query.Database;
        var collection = query.Collection;
        var executedAt = DateTimeOffset.UtcNow;
        var executionId = Guid.NewGuid();
        LastAgentQueryExecution = null;
        string? executionErrorCode = null;
        var executionOrigins = new List<EsilvaSoft.KapibaraStudio.Core.Agents.AgentQueryOrigin>
        {
            new(profile.Id, profile.SourceGenerationId, database, request.Console is null ? collection : null)
        };
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        _latestExecutionId = executionId;
        using var operation = BeginExecution(F("executingQuery", profile.Name, database));
        if (_disposed)
        {
            operation.Complete(ApplicationOperationStatus.Cancelled);
            return;
        }
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(operation.Token);
        _cancellation = cancellation;
        IsRunning = true;
        Errors = "";
        Messages = "";
        Metrics = "";
        _resultState.IsRenderable = false; _resultState.Policy = request.UuidPolicy; _resultState.ProfileId = profile.Id; _resultState.SourceGenerationId = profile.SourceGenerationId; _resultState.IsConsole = request.Console is not null; _resultState.EmptyKey = null;
        ClearResults("executing");
        SetStatus("executing");
        try
        {
            cancellation.Token.ThrowIfCancellationRequested();
            if (request.Console is { } console)
            {
                var result = await _workspace.ExecuteConsoleAsync(console, ConfirmConsoleWrite, cancellation.Token);
                if (_disposed) cancellation.Token.ThrowIfCancellationRequested();
                executionErrorCode = result.ErrorCode;
                foreach (var connectionId in result.ConnectionsUsed.Where(id => id != profile.Id))
                    executionOrigins.Add(new(connectionId, result.ConnectionGenerations.GetValueOrDefault(connectionId), null, null));
                _resultState.EmptyKey = result.Results.Count == 0 ? "consoleNoResult" : null;
                _resultState.Metrics = F("consoleMetrics", result.Results.Count, result.Duration.TotalMilliseconds.ToString("F0", System.Globalization.CultureInfo.InvariantCulture), result.Environment, console.DocumentLimit);
                await SetResultsAsync(() => result.Results.Select(item => StructuredResultSet.FromConsoleLocalized(item, LocalizationViewModel.Current.Resolve)).ToArray(), result.Results, learningConsent, cancellation.Token);
                Messages = result.Messages; Errors = result.Error ?? "";
                SetStatus(result.IsCanceled ? "statusCancelled" : result.IsTimedOut ? "timedOut" : result.Error is null ? "statusSuccess" : "statusError");
                ResultTabIndex = result.Error is null ? 0 : 2;
            }

            else
            {
                var result = await _workspace.QueryAsync(profile, query, cancellation.Token);
                cancellation.Token.ThrowIfCancellationRequested();
                var completeness = query.ProjectionJson is null || ExtendedJsonComparer.AreEquivalent(query.ProjectionJson, "{}") ? ResultCompleteness.Complete : ResultCompleteness.PartialProjection;
                _resultState.EmptyKey = result.Documents.Count == 0 ? "noDocumentsFound" : null;
                _resultState.Metrics = F("documentsMetrics", result.Documents.Count, query.Limit, result.Duration.TotalMilliseconds.ToString("F0", System.Globalization.CultureInfo.InvariantCulture)) + (result.IsTruncated ? T("resultLimited") : "");
                await SetResultsAsync(() => [StructuredResultSet.FromDocuments(1, new ResultOrigin(T("resultQuery"), profile.Id, profile, database, collection),
                    result.Documents, result.IsTruncated, completeness, "find")], null, learningConsent, cancellation.Token);
                SetStatus("statusSuccess");
                ResultTabIndex = 0;
                if (request.SaveQueryHistory)
                {
                    cancellation.Token.ThrowIfCancellationRequested();
                    try
                    {
                        var entry = QueryHistoryEntry.Create(profile.Id, query);
                        await _workspace.SaveQueryHistoryAsync(entry, cancellation.Token);
                        if (_disposed) cancellation.Token.ThrowIfCancellationRequested();
                        History.Insert(0, entry);
                        while (History.Count > 50) History.RemoveAt(History.Count - 1);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException && !_disposed) { Messages = F("queryCompletedHistoryNotSaved", DesktopOperationErrorMessages.Describe(ex)); }
                }
            }
        }
        catch (Exception ex) when (cancellation.IsCancellationRequested && (_disposed || ex is OperationCanceledException))
        {
            executionErrorCode = "Cancelled";
            SetStatus("statusCancelled");
            if (!_resultState.IsRenderable) SetResultState("queryInterrupted");
            Messages = T("writeEffectsNotReverted");
            ResultTabIndex = 1;
        }
        catch (Exception ex)
        {
            executionErrorCode = ex.GetType().Name;
            SetStatus("executionFailed");
            SetExecutionError(ex);
            if (!_resultState.IsRenderable) SetResultState("executionIncomplete");
            ResultTabIndex = 2;
        }
        finally
        {
            try
            {
                var status = _disposed || _statusKey == "statusCancelled" ? ApplicationOperationStatus.Cancelled
                    : Errors.Length > 0 || _statusKey == "executionFailed" ? ApplicationOperationStatus.Error : ApplicationOperationStatus.Success;
                var description = $"{Status} — {profile.Name} › {database}";
                if (_statusKey is { } statusKey)
                    operation.CompleteWorkspaceExecution(status, description, new(statusKey, profile.Name, database));
                else
                    operation.Complete(status, description);
            }
            finally
            {
                _cancellation = null;
                IsRunning = false;
            }
            // An idle notification can synchronously start the next request or remove this tab.
            if (!_disposed && _latestExecutionId == executionId) ApplyPendingUuidPolicy();
            if (!_disposed && _latestExecutionId == executionId)
                LastAgentQueryExecution = CaptureQueryExecution(executionId, executedAt, executionOrigins,
                    executionErrorCode, System.Diagnostics.Stopwatch.GetElapsedTime(started));
        }
    }

    private ApplicationOperationScope BeginExecution(string description)
    {
        _startingExecution = true;
        try { return Operations.Begin(description, ApplicationOperationPriority.High); }
        finally { _startingExecution = false; }
    }

    private void SetExecutionError(Exception exception)
    {
        var text = OperationErrorMessages.DescribeAndCapture(exception, out var description, localize: LocalizationViewModel.Current.Resolve);
        _displayedOperationError = description;
        SetProperty(ref _errors, text, nameof(Errors));
    }

    [RelayCommand] private void Cancel() { _cancellation?.Cancel(); _presentationCancellation?.Cancel(); }

    public async Task SaveAsync(string path, bool overwriteExternalChanges = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        if (!Path.IsPathFullyQualified(path)) throw new ArgumentException("O arquivo precisa ter caminho absoluto.", nameof(path));
        path = Path.GetFullPath(path);
        var text = Text;
        var encoding = FileEncoding;
        var hasBom = FileHasBom;
        var samePath = !string.IsNullOrEmpty(FilePath) && Path.IsPathFullyQualified(FilePath) &&
            string.Equals(path, Path.GetFullPath(FilePath), OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
        // A restored legacy draft has no revision: ask before replacing its file.
        var expected = overwriteExternalChanges ? null : samePath ? FileRevision ?? TextFileRevision.Missing : TextFileRevision.Missing;
        var persistInput = PersistInput; var input = InputJson; var historyEnabled = ScriptHistoryEnabled;
        await _fileOperationGate.WaitAsync();
        try
        {
            var revision = await _workspace.SaveTextDocumentAsync(path, text, encoding, hasBom, expected);
            FilePath = path;
            FileRevision = revision;
            _savedText = text;
            IsDirty = Text != _savedText;
            SetStatus("savedFile");
            DraftChanged?.Invoke(this, EventArgs.Empty);
        }
        finally { _fileOperationGate.Release(); }
        if (historyEnabled)
        {
            try { await _workspace.SaveScriptHistoryAsync(ScriptHistoryEntry.Create(path, inputJson: persistInput ? input : null)); }
            catch (Exception ex) { Messages = F("savedFileHistoryNotSaved", DesktopOperationErrorMessages.Describe(ex)); }
        }
    }

    public async Task OpenAsync(string path)
    {
        await _fileOperationGate.WaitAsync();
        try
        {
            var document = await _workspace.LoadTextDocumentAsync(path);
            _restoring = true;
            Text = document.Content;
            FilePath = document.Path;
            FileEncoding = document.Encoding;
            FileHasBom = document.HasBom;
            FileRevision = document.Revision;
            _savedText = document.Content;
            IsDirty = false;
        }
        finally { _restoring = false; _fileOperationGate.Release(); }
        DraftChanged?.Invoke(this, EventArgs.Empty);
    }

    public WorkspaceDraft Snapshot() => new()
    {
        Id = Id, ContainsResultData = ContainsResultData, ProfileId = Profile?.Id ?? MissingProfileId, TargetHost = Profile?.TargetHost ?? MissingTargetHost, Database = Database, Collection = Collection,
        Mode = Mode, LegacyMode = LegacyMode, Text = Text, InputJson = PersistInput ? InputJson : null, FilePath = FilePath,
        FileEncoding = FileEncoding.ToString(), FileHasBom = FileHasBom,
        FileRevisionLength = FileRevision?.Length, FileRevisionLastWriteTimeUtc = FileRevision?.LastWriteTimeUtc,
        FileRevisionSha256 = FileRevision?.Sha256, SavedText = _savedText,
        IsDirty = IsDirty, Projection = Projection, Sort = Sort, Limit = Limit, Skip = Skip,
        Hint = Hint, Comment = Comment, Collation = Collation, BatchSize = BatchSize, MaxTimeMs = MaxTimeMs,
        HistoryEnabled = HistoryEnabled, ScriptHistoryEnabled = ScriptHistoryEnabled
    };

    public void Restore(WorkspaceDraft draft, ConnectionProfile? profile)
    {
        _restoring = true;
        Id = draft.Id;
        MissingProfileId = draft.ProfileId;
        MissingTargetHost = draft.TargetHost;
        Profile = profile is null ? null : profile with { TargetHost = draft.TargetHost ?? profile.TargetHost };
        Database = draft.Database;
        Collection = draft.Collection;
        LegacyMode = IsLegacyMode(draft.Mode) ? draft.Mode : draft.LegacyMode;
        Mode = IsLegacyMode(draft.Mode) ? "Texto" : draft.Mode == "Consulta JSON" ? "Console" : Modes.Contains(draft.Mode) ? draft.Mode : "Console";
        Text = draft.Mode == "Consulta JSON" ? ConsoleScripts.FromQuery(WorkspaceTabExecutionRequest.NormalizeQuery(
            new(draft.Database, draft.Collection, draft.Text, ProjectionJson: draft.Projection, SortJson: draft.Sort,
                Limit: draft.Limit, Skip: draft.Skip, HintJson: draft.Hint, MaxTimeMs: draft.MaxTimeMs,
                Comment: draft.Comment, BatchSize: draft.BatchSize, CollationJson: draft.Collation))) : draft.Text;
        FilePath = draft.FilePath;
        FileEncoding = Enum.TryParse<TextFileEncoding>(draft.FileEncoding, out var encoding) && Enum.IsDefined(encoding) ? encoding : TextFileEncoding.Utf8;
        FileHasBom = draft.FileHasBom;
        FileRevision = draft.FileRevisionLength is { } length && draft.FileRevisionLastWriteTimeUtc is { } modified && draft.FileRevisionSha256 is { } hash
            ? new TextFileRevision(length, modified, hash) : null;
        PersistInput = draft.InputJson is not null;
        InputJson = draft.InputJson ?? "{}";
        Projection = draft.Projection;
        Sort = draft.Sort;
        Limit = Math.Clamp(draft.Limit, 1, 1000);
        Skip = Math.Max(0, draft.Skip);
        Hint = draft.Hint; Comment = draft.Comment; Collation = draft.Collation;
        BatchSize = Math.Clamp(draft.BatchSize, 1, 10000); MaxTimeMs = Math.Clamp(draft.MaxTimeMs, 1, 600000);
        HistoryEnabled = draft.HistoryEnabled; ScriptHistoryEnabled = draft.ScriptHistoryEnabled;
        IsDirty = draft.IsDirty || draft.Mode == "Consulta JSON";
        IsConnected = false;
        _savedText = draft.SavedText ?? (IsDirty ? null : Text);
        _restoring = false;
        OnPropertyChanged(nameof(HasLegacyRecovery));
        OnPropertyChanged(nameof(LegacyRecoveryNotice));
    }

    private MongoQuery BuildQuery(string text) => WorkspaceTabExecutionRequest.NormalizeQuery(
        new(Database, Collection, text, ProjectionJson: Projection, SortJson: Sort, Limit: Limit, Skip: Skip,
            HintJson: Hint, MaxTimeMs: MaxTimeMs, Comment: Comment, BatchSize: BatchSize, CollationJson: Collation));

    [RelayCommand] private async Task NextPageAsync() { if (!CanExecute || !IsQuery) return; Skip = Math.Min(1000000, Skip + Limit); await ExecuteCommand.ExecuteAsync(null); }
    [RelayCommand] private async Task PreviousPageAsync() { if (!CanExecute || !IsQuery) return; Skip = Math.Max(0, Skip - Limit); await ExecuteCommand.ExecuteAsync(null); }
    [RelayCommand] private async Task FirstDocumentsAsync() { if (IsRunning || !IsQuery) return; Text = "{}"; Skip = 0; if (CanExecute) await ExecuteCommand.ExecuteAsync(null); }

    public ObservableCollection<MqlSuggestion> Suggestions { get; } = [];
    public ObservableCollection<QueryHistoryEntry> History => _history.History;
    public ObservableCollection<SavedQuery> SavedQueries => _history.SavedQueries;
    public ObservableCollection<ScriptHistoryEntry> ScriptHistory => _history.ScriptHistory;

    [ObservableProperty] private string _savedQueryName = "";
    [ObservableProperty] private bool _savedQueryIsFavorite;
    [ObservableProperty] private QueryHistoryEntry? _selectedHistory;
    [ObservableProperty] private SavedQuery? _selectedSavedQuery;
    [ObservableProperty] private ScriptHistoryEntry? _selectedScriptHistory;
    [ObservableProperty] private MqlSuggestion? _selectedSuggestion;

    [RelayCommand]
    private async Task LoadHistoryAsync()
    {
        var generation = ++_historyGeneration;
        var profile = Profile;
        try
        {
            await _history.LoadAsync(profile, () => generation == _historyGeneration,
                () => HistoryEnabled, () => ScriptHistoryEnabled);
        }
        catch (Exception ex) { Errors = DesktopOperationErrorMessages.Describe(ex); ResultTabIndex = 2; }
    }

    [RelayCommand]
    private void ApplyHistory()
    {
        if (IsRunning) return;
        var query = SelectedHistory?.ToQuery() ?? SelectedSavedQuery?.ToQuery();
        if (query is null) return;
        Mode = "Console"; Database = query.Database; Collection = query.Collection;
        Text = ConsoleScripts.FromQuery(query); Projection = query.ProjectionJson ?? ""; Sort = query.SortJson ?? "";
        Limit = query.Limit; Skip = query.Skip;
        Hint = query.HintJson ?? ""; Comment = query.Comment ?? ""; Collation = query.CollationJson ?? "";
        BatchSize = query.BatchSize ?? 100; MaxTimeMs = query.MaxTimeMs ?? 30000;
    }

    [RelayCommand]
    private async Task SaveQueryAsync()
    {
        if (Profile is null || !IsQuery) return;
        try
        {
            var query = BuildQuery(Text);
            var saved = SavedQuery.Create(SavedQueryName, Profile.Id, query, SavedQueryIsFavorite);
            if (SelectedSavedQuery is { } existing) saved = saved with { Id = existing.Id };
            await _workspace.SaveSavedQueryAsync(saved);
            await LoadHistoryAsync();
        }
        catch (Exception ex) { Errors = DesktopOperationErrorMessages.Describe(ex); ResultTabIndex = 2; }
    }

    partial void OnSelectedSavedQueryChanged(SavedQuery? value)
    {
        if (value is null) return;
        SavedQueryName = value.Name; SavedQueryIsFavorite = value.IsFavorite;
    }

    [RelayCommand]
    private void NewSavedQuery()
    {
        SelectedSavedQuery = null;
        SavedQueryName = "";
        SavedQueryIsFavorite = false;
    }

    [RelayCommand]
    private async Task DeleteSavedQueryAsync()
    {
        if (SelectedSavedQuery is null) return;
        try
        {
            await _workspace.DeleteSavedQueryAsync(SelectedSavedQuery.Id);
            NewSavedQuery();
            await LoadHistoryAsync();
        }
        catch (Exception ex) { Errors = DesktopOperationErrorMessages.Describe(ex); }
    }

    /// <summary>Completed user execution only; transient and independent of presentation/selected result set.</summary>
    public AgentQueryExecutionSnapshot? LastAgentQueryExecution { get; private set; }

    private AgentQueryExecutionSnapshot CaptureQueryExecution(Guid executionId, DateTimeOffset startedAt,
        List<AgentQueryOrigin> origins, string? errorCode, TimeSpan duration)
    {
        var primary = origins[0];
        var results = WorkspaceTabAgentSnapshots.CaptureResults(primary, ResultSets);
        return new AgentQueryExecutionSnapshot(executionId, Id.ToString("N"), startedAt,
            Status, errorCode, Messages, Errors, duration, origins, results);
    }
    private long _editorRevision;

    /// <summary>
    /// Supplied by the view currently showing this tab; returns the editor selection or null. It must be called on
    /// the UI thread and never outlive the view (the view guards it against showing another tab).
    /// </summary>
    public Func<string?>? EditorSelectionProvider { get; set; }
    public Func<IAgentBufferEditor?>? EditorBufferProvider { get; set; }

    /// <summary>Monotonic revision of the editor text (incremented on every change).</summary>
    public long EditorRevision => Interlocked.Read(ref _editorRevision);

    partial void OnTextChanged(string value) => Interlocked.Increment(ref _editorRevision);

    /// <summary>
    /// Immutable view of this tab for the chat, captured synchronously on the UI thread before any await. Mirrors the
    /// visible tab context: in Console mode the collection belongs to the script, not to the tab destination.
    /// </summary>
    public AgentWorkspaceContext CaptureAgentChatSnapshot()
    {
        string? selection;
        try
        {
            selection = EditorSelectionProvider?.Invoke();
        }
        catch (Exception)
        {
            selection = null; // A view in teardown shares nothing rather than failing the capture.
        }

        var database = string.IsNullOrWhiteSpace(Database) ? null : Database;
        var collection = IsConsole || database is null || string.IsNullOrWhiteSpace(Collection) ? null : Collection;
        return new AgentWorkspaceContext(DateTimeOffset.UtcNow, ActiveFilePath: FilePath,
            ActiveFileName: string.IsNullOrWhiteSpace(FilePath) ? Title.TrimEnd(' ', '•') : Path.GetFileName(FilePath),
            TabId: Id.ToString("N"), DocumentVersion: EditorRevision, BufferText: Text,
            ConnectionId: Profile?.Id.ToString("D"), ConnectionName: Profile?.Name,
            DatabaseName: database, CollectionName: collection) { QueryExecution = LastAgentQueryExecution };
    }



    private readonly WorkspaceTabPrefixCache _prefixCache = new();

    private (string Key, CancellationToken Lifetime) CapturePrefixCacheSession(string language) =>
        _prefixCache.Capture((Profile?.Id, Database, Collection, language, FilePath));

    /// <summary>
    /// Provider da IA explícita (<c>Ctrl+;</c>), atribuído pela composição do workspace. Nulo em abas isoladas
    /// (design-time ou teste), caso em que o atalho cai direto no fallback da lista tradicional.
    /// </summary>
    /// <remarks>
    /// A camada Desktop nunca constrói o pipeline, o serviço de modelo nem o runtime: recebe a interface de
    /// <c>Application</c> e a consome. Prioridade, fila, cooldown e política de carga continuam sendo decisão de quem
    /// a implementa.
    /// </remarks>
    public IAiCompletionProvider? AiCompletion { get; set; }

    /// <summary>
    /// Pedido explícito à IA local a partir do estado capturado do editor. Devolve <see langword="null"/> quando esta
    /// aba não tem provider — a view mostra o fallback em vez de um fluxo vazio.
    /// </summary>
    /// <remarks>
    /// Todo o contexto (texto, cursor, destino, preferências, campos observados) é capturado aqui, de forma síncrona,
    /// antes de qualquer await: o fluxo devolvido é preguiçoso e só começa a gerar quando a view o enumera. Abandonar
    /// a enumeração (ou cancelar o token) interrompe a geração — é o que o <c>Esc</c> e uma nova edição fazem.
    /// </remarks>
    /// <param name="text">Texto completo do editor no instante do atalho.</param>
    /// <param name="caret">Cursor no instante do atalho.</param>
    /// <param name="token">Cancelamento cooperativo pertencente a esta view/aba.</param>
    public IAsyncEnumerable<AiCompletionUpdate>? RequestAiCompletionAsync(string text, int caret, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (AiCompletion is not { } provider) return null;
        var settings = Autocomplete.Settings;
        var request = new AiGenerationRequest(CaptureAiContextSnapshot(text, caret), settings);
        return provider.RequestAsync(request, token);
    }

    /// <summary>
    /// Mesma captura de contexto do autocomplete tradicional (<see cref="CaptureAutocompleteRequest"/>): destino,
    /// campos observados nos resultados, nomes conhecidos e comandos recentes desta conexão/banco. A diferença é o
    /// produto — aqui o pipeline de contexto da Fase 3 recebe o snapshot cru e decide o recorte sob orçamento.
    /// </summary>
    /// <param name="text">Texto completo do editor.</param>
    /// <param name="caret">Cursor.</param>
    public AutocompleteContextSnapshot CaptureAiContextSnapshot(string text, int caret)
    {
        ArgumentNullException.ThrowIfNull(text);
        var clamped = Math.Clamp(caret, 0, text.Length);
        var fields = GetObservedCompletionFields(text[..clamped]);
        var names = KnownAutocompleteNames().Concat([Profile?.Name ?? "", Database, Collection]).ToArray();
        var history = ConsoleHistory.Where(entry => entry.ProfileId == Profile?.Id && entry.Database == Database)
            .OrderByDescending(entry => entry.ExecutedAt).Take(3).Select(entry => entry.Script).ToArray();
        var language = "Mongo Console JavaScript";
        var session = CapturePrefixCacheSession(language);
        var (targetCollection, targetFields) = CaptureTargetFields(text[..clamped]);
        return new AutocompleteContextSnapshot(text, clamped, language, InputJson, fields, names, history, FilePath)
        {
            PrefixCacheSessionKey = session.Key, PrefixCacheSessionLifetime = session.Lifetime,
            TargetCollection = targetCollection, TargetFields = targetFields
        };
    }

    /// <summary>
    /// Campos e tipos da coleção alvo do statement no cursor, para o contrato <c>editor-context-v2</c>. Lê o schema
    /// inferido já em cache (<see cref="PipelineInputSchema"/>, com <c>Peek</c>: nunca agenda I/O) e só quando o alvo
    /// é desta conexão; sem alvo resolvido ou sem schema em cache, nada é enviado.
    /// </summary>
    private (string? Collection, IReadOnlyList<AutocompleteTargetField>? Fields) CaptureTargetFields(string prefix)
    {
        if (Profile is not { } profile || PipelineInputSchema is not { } resolve) return (null, null);
        var target = MongoCompletionTarget.Resolve(prefix, CaptureSyntaxContext());
        if (target is null || target.Connection != profile.Name || target.Database.Length == 0 || target.Collection.Length == 0)
            return (null, null);
        var schema = resolve(new EsilvaSoft.KapibaraStudio.Autocomplete.Core.CatalogScope(
            EsilvaSoft.KapibaraStudio.Autocomplete.Core.ConnectionIdentity.From(profile), target.Database, target.Collection));
        var fields = AutocompleteTargetField.FromSchema(schema);
        return fields.Count == 0 ? (null, null) : (target.Collection, fields);
    }


    private readonly WorkspaceTabResults _resultState = new();

    // Results live only in memory for this tab: Snapshot() never includes them; a new execution or destination change discards them.
    public ObservableCollection<ResultDocumentViewModel> ResultDocuments => _resultState.ResultDocuments;
    [ObservableProperty] private ResultDocumentViewModel? _selectedDocument;
    public ObservableCollection<ResultNodeViewModel> ResultTree => _resultState.ResultTree;
    public IReadOnlyList<ResultTextSegment> ResultSegments { get; private set; } = [];
    [ObservableProperty] private ResultViewMode _resultView = ResultViewMode.Json;
    [ObservableProperty] private ResultNodeViewModel? _selectedResultNode;
    [ObservableProperty] private string _resultTreeStatus = "";
    // Canonical Extended JSON remains the source for identity, editing and export; ObjectId/UUID constructors are presentation only.
    [ObservableProperty] private UuidDisplayPolicy _uuidPolicy = UuidDisplayPolicy.Default;
    public IReadOnlyList<StructuredResultSet> ResultSets => _resultState.Sets;
    /// <summary>Extended JSON of the selected result set, used by export and field inference.</summary>
    public IReadOnlyList<string> Documents
    {
        get => _resultState.Documents;
        private set
        {
            _resultState.Documents = value;
            OnPropertyChanged(nameof(CanExport));
        }
    }
    public bool IsJsonResultView { get => ResultView == ResultViewMode.Json; set => ChooseResultView(value, ResultViewMode.Json); }
    public bool IsTreeResultView { get => ResultView == ResultViewMode.Tree; set => ChooseResultView(value, ResultViewMode.Tree); }
    public bool HasResultTree => ResultTree.Count > 0;
    public bool HasSelectedDocument => SelectedDocument is not null;
    public string CopyJsonHint => SelectedDocument is { } document
        ? LocalizationViewModel.Current.Format("copySelectedJsonHint", document.Summary)
        : LocalizationViewModel.Current.Resolve("selectDocumentToCopy");
    public bool CanExport => Documents.Count > 0 && !IsRunning;

    /// <summary>Raised when the user picks JSON or tree in this tab (the workspace keeps it as the next default).</summary>
    public event EventHandler<ResultViewMode>? ResultViewChosen;

    private void ChooseResultView(bool chosen, ResultViewMode mode)
    {
        if (!chosen) return;
        ResultView = mode;
        ResultTabIndex = 0;
        ResultViewChosen?.Invoke(this, mode);
    }

    partial void OnResultViewChanged(ResultViewMode value)
    {
        OnPropertyChanged(nameof(IsJsonResultView));
        OnPropertyChanged(nameof(IsTreeResultView));
        SyncTreeSelection();
    }

    partial void OnSelectedDocumentChanged(ResultDocumentViewModel? value)
    {
        OnPropertyChanged(nameof(HasSelectedDocument));
        OnPropertyChanged(nameof(CopyJsonHint));
        if (!_resultState.IsSynchronizingSelection) SyncTreeSelection();
    }

    partial void OnSelectedResultNodeChanged(ResultNodeViewModel? value)
    {
        if (_resultState.IsSynchronizingSelection || value?.Document is not { } document || ReferenceEquals(document, SelectedDocument)) return;
        var previous = _resultState.IsSynchronizingSelection;
        _resultState.IsSynchronizingSelection = true;
        try { SelectResultDocumentCore(document); }
        finally { _resultState.IsSynchronizingSelection = previous; }
    }

    /// <summary>Selects a document from any view; in the Console the owning result set becomes the selected set.</summary>
    public void SelectResultDocument(ResultDocumentViewModel document)
    {
        ArgumentNullException.ThrowIfNull(document);
        if (!ReferenceEquals(document, SelectedDocument)) SelectResultDocumentCore(document);
    }

    private void SelectResultDocumentCore(ResultDocumentViewModel document)
    {
        if (_resultState.IsConsole && _resultState.ConsoleFor(document.Document.Set) is { } console && !ReferenceEquals(console, SelectedConsoleResult))
        {
            _resultState.PendingSelection = document;
            try { SelectedConsoleResult = console; }
            finally { _resultState.PendingSelection = null; }
        }
        SelectedDocument = document;
    }

    /// <summary>Opening an editable copy reads nothing; availability depends only on the captured result.</summary>
    public static ResultEditAvailability GetEditAvailability(ResultDocumentViewModel document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var set = document.Document.Set;
        if (!document.Document.IsValid) return new(false, LocalizationViewModel.Current.Resolve("invalidJsonNoEdit"));
        if (!set.Origin.HasCollection) return new(false, LocalizationViewModel.Current.Resolve("resultNoCollection"));
        if (document.IdentityFilter is null) return new(false, LocalizationViewModel.Current.Resolve("resultNoIdentity"));
        return set.Completeness switch
        {
            ResultCompleteness.PartialProjection => new(false, LocalizationViewModel.Current.Resolve("partialProjectionEdit")),
            ResultCompleteness.Derived => new(false, LocalizationViewModel.Current.Resolve("derivedResultEdit")),
            ResultCompleteness.Unknown => new(false, LocalizationViewModel.Current.Resolve("unknownOriginEdit")),
            _ => new(true, "")
        };
    }

    /// <summary>
    /// Opens the copy held in memory without querying or writing. Saving is an explicit, confirmed action that reads the
    /// document again by <c>_id</c> and still uses the <c>$$ROOT</c> precondition.
    /// </summary>
    public DocumentMutationViewModel CreateResultDocumentEditor(ResultDocumentViewModel document)
    {
        var availability = GetEditAvailability(document);
        if (!availability.CanOpen) throw new InvalidOperationException(availability.Reason);
        var origin = document.Document.Set.Origin;
        // A Console result may originate from a different connection. Check the tab's continuity
        // independently, keeping the result's own profile and namespace as the only write target.
        var connectionRevision = _connectionRevision;
        return new(_workspace, origin.Profile!, origin.Database!, origin.Collection!, document, "Editar", rereadBeforeWrite: true,
            writeBlockReason: () => IsRunning ? T("waitExecutionBeforeSave")
                : !IsConnected ? T("connectionClosedBeforeSave")
                : connectionRevision != _connectionRevision ? T("profileChangedReopen") : null);
    }

    private void ShowSetDocuments(StructuredResultSet? set)
    {
        var views = _resultState.ViewsFor(set);
        Documents = set?.Documents?.Select(document => document.Json).ToArray() ?? [];
        SelectedDocument = _resultState.SelectVisibleDocument(views, SelectedDocument);
        if (!_resultState.IsSynchronizingSelection) SyncTreeSelection();
    }

    private void SyncTreeSelection()
    {
        if (SelectedResultNode?.Document is { } current && ReferenceEquals(current, SelectedDocument)) return;
        var previous = _resultState.IsSynchronizingSelection;
        _resultState.IsSynchronizingSelection = true;
        try { SelectedResultNode = SelectedDocument is { } document ? _resultState.FindDocumentNode(document) : null; }
        finally { _resultState.IsSynchronizingSelection = previous; }
    }

    partial void OnUuidPolicyChanged(UuidDisplayPolicy value) => ApplyPendingUuidPolicy();
    private void ApplyPendingUuidPolicy()
    {
        // An execution renders with the policy captured at its start; a later preference is applied from canonical data once idle.
        if (_disposed || IsRunning || !_resultState.IsRenderable || ReferenceEquals(_resultState.Policy, UuidPolicy)) return;
        _resultState.Policy = UuidPolicy;
        RenderResults();
    }

    private async Task SetResultsAsync(Func<StructuredResultSet[]> createSets, IReadOnlyList<ConsoleResultSet>? console,
        SchemaLearningConsent? learningConsent, CancellationToken token)
    {
        var policy = _resultState.Policy; var profileId = _resultState.ProfileId; var isConsole = _resultState.IsConsole;
        var prepared = await Task.Run(() =>
        {
            token.ThrowIfCancellationRequested();
            var sets = createSets();
            return (Sets: sets, Presentation: WorkspaceResultProjector.Prepare(sets, policy, profileId, isConsole, token));
        }, token);
        token.ThrowIfCancellationRequested();
        _resultState.ReplaceSets(prepared.Sets, console);
        ConsoleResults.Clear();
        LocalizedConsoleResults.Clear();
        if (console is not null)
            foreach (var set in console)
            {
                ConsoleResults.Add(set);
                LocalizedConsoleResults.Add(new(set));
            }
        _resultState.IsRenderable = true;
        ApplyPresentation(prepared.Presentation);
        if (_disposed) token.ThrowIfCancellationRequested();
        NotifySchemaLearning(prepared.Sets, learningConsent);
    }

    /// <summary>
    /// L13 hook (schema-learning.md § Fluxo e isolamento): called only after the result is already assigned and
    /// rendered to this tab, never before. <see cref="EsilvaSoft.KapibaraStudio.Application.WorkspaceService.SchemaLearning"/>
    /// is null-safe by design — a missing service (feature off, DI absent in a test) makes this a no-op — and
    /// <see cref="SchemaLearningService.NotifyCapturedResultDelivered"/>
    /// itself never throws, so this call can never fail the execution that already succeeded for the user.
    /// </summary>
    private void NotifySchemaLearning(StructuredResultSet[] sets, SchemaLearningConsent? learningConsent)
    {
        if (_workspace.SchemaLearning is not { } schemaLearning || sets.Length == 0) return;
        var executionId = Guid.NewGuid();
        foreach (var set in sets)
            schemaLearning.NotifyCapturedResultDelivered(learningConsent, set, executionId, set.Number, 0,
                observedGenerationId: _resultState.SourceGenerationId);
    }

    private void ClearResults(string stateKey)
    {
        _presentationCancellation?.Cancel();
        _resultState.Reset();
        ConsoleResults.Clear();
        LocalizedConsoleResults.Clear();
        SelectedConsoleResult = null;
        SelectedLocalizedConsoleResult = null;
        var previous = _resultState.IsSynchronizingSelection;
        _resultState.IsSynchronizingSelection = true;
        try
        {
            SelectedResultNode = null;
            SelectedDocument = null;
            ResultTree.Clear();
            ResultDocuments.Clear();
        }
        finally { _resultState.IsSynchronizingSelection = previous; }
        ResultSegments = [];
        Documents = [];
        SetResultState(stateKey);
        OnPropertyChanged(nameof(HasResultTree));
    }

    private void SetResultState(string key)
    {
        var text = T(key);
        Results = text;
        ResultTreeStatus = text;
        _resultStateKey = key;
    }

    private void RenderResults()
    {
        if (_disposed) return;
        _presentationCancellation?.Cancel();
        if (_resultState.Sets.Sum(set => set.Documents?.Sum(document => (long)document.Json.Length) ?? set.Json.Length) <= 65536)
            ApplyPresentation(WorkspaceResultProjector.Prepare(_resultState.Sets, _resultState.Policy, _resultState.ProfileId, _resultState.IsConsole, CancellationToken.None));
        else _ = RenderLargeResultsAsync();
    }

    private async Task RenderLargeResultsAsync()
    {
        var sets = _resultState.Sets; var policy = _resultState.Policy; var profileId = _resultState.ProfileId; var isConsole = _resultState.IsConsole;
        using var operation = Operations.Begin(LocalizationViewModel.Current.Resolve("updatingBsonPresentation"), ApplicationOperationPriority.Normal);
        if (_disposed)
        {
            operation.Complete(ApplicationOperationStatus.Cancelled);
            return;
        }
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(operation.Token);
        _presentationCancellation = cancellation;
        try
        {
            var presentation = await Task.Run(() => WorkspaceResultProjector.Prepare(sets, policy, profileId, isConsole, cancellation.Token), cancellation.Token);
            cancellation.Token.ThrowIfCancellationRequested();
            if (!ReferenceEquals(sets, _resultState.Sets) || !ReferenceEquals(policy, _resultState.Policy)) return;
            ApplyPresentation(presentation);
            operation.Complete(ApplicationOperationStatus.Success, LocalizationViewModel.Current.Resolve("bsonPresentationUpdated"));
        }
        catch (OperationCanceledException) { operation.Complete(ApplicationOperationStatus.Cancelled, LocalizationViewModel.Current.Resolve("bsonPresentationCancelled")); }
        catch (Exception ex) { Errors = DesktopOperationErrorMessages.Describe(ex); operation.Complete(ApplicationOperationStatus.Error, LocalizationViewModel.Current.Resolve("bsonPresentationFailed")); }
        finally { if (ReferenceEquals(_presentationCancellation, cancellation)) _presentationCancellation = null; }
    }

    private void ApplyPresentation(ResultPresentation presentation)
    {
        var previous = SelectedDocument?.Document is { } selected ? (selected.Set.Number, selected.Position) : ((int Set, int Position)?)null;
        _resultState.ApplyViews(presentation);
        ResultSegments = presentation.Segments;
        Results = _resultState.EmptyKey is { } emptyKey ? T(emptyKey) : presentation.Text;
        Metrics = _resultState.Metrics + " · IDs " + IdentifierRepresentationService.DisplayName(_resultState.Policy.Mode) + " · UUID " + UuidCodec.DisplayName(presentation.Primary)
            + (presentation.Unknown == 0 ? "" : LocalizationViewModel.Current.Format("legacyUuidSuffix", presentation.Unknown));
        BuildResultTree();
        var target = previous is { } key ? _resultState.FindDocument(key.Set, key.Position) : null;
        RestoreSelection(target);
    }

    private void BuildResultTree()
    {
        var previous = _resultState.IsSynchronizingSelection;
        _resultState.IsSynchronizingSelection = true;
        try
        {
            SelectedResultNode = null;
            ResultTree.Clear();
        }
        finally { _resultState.IsSynchronizingSelection = previous; }
        _resultState.PopulateTree();
        ResultTreeStatus = ResultTree.Count == 0 ? T(_resultState.EmptyKey ?? "noResults") : "";
        OnPropertyChanged(nameof(HasResultTree));
    }

    private void RestoreSelection(ResultDocumentViewModel? target)
    {
        _resultState.PendingSelection = target;
        try
        {
            if (_resultState.IsConsole)
            {
                var console = target is not null ? _resultState.ConsoleFor(target.Document.Set)
                    : SelectedConsoleResult is { } current && ConsoleResults.Contains(current) ? current
                    : ConsoleResults.FirstOrDefault(set => set.Documents is { Count: > 0 });
                if (ReferenceEquals(console, SelectedConsoleResult)) ShowSetDocuments(console is null ? null : _resultState.GetSet(console));
                else SelectedConsoleResult = console;
            }
            else ShowSetDocuments(_resultState.Sets.Length > 0 ? _resultState.Sets[0] : null);
        }
        finally { _resultState.PendingSelection = null; }
        SyncTreeSelection();
    }

    public async Task<DocumentMutationViewModel> CreateDocumentMutationAsync(string operation)
    {
        if (Profile is null || !IsConnected || IsRunning) throw new InvalidOperationException(LocalizationViewModel.Current.Resolve("editNeedsConnectedCollection"));
        var profile = IsConsole ? SelectedConsoleResult?.SourceProfile : Profile;
        var database = IsConsole ? SelectedConsoleResult?.Database : Database;
        var collection = IsConsole ? SelectedConsoleResult?.Collection : Collection;
        if (profile is null || string.IsNullOrWhiteSpace(database) || string.IsNullOrWhiteSpace(collection)) throw new InvalidOperationException(LocalizationViewModel.Current.Resolve("editResultNeedsCollection"));
        var selected = SelectedDocument;
        var representation = UuidPolicy.ResolveOptions(profile.Id);
        profile.EnsureWriteAllowed();
        if (operation == "Inserir") return new(_workspace, profile, database, collection, null, operation);
        if (selected?.IdentityFilter is null) throw new InvalidOperationException(LocalizationViewModel.Current.Resolve("editDocumentNeedsId"));
        // Fetch the complete document explicitly before editing a potentially projected result.
        var page = await _workspace.QueryAsync(profile, new MongoQuery(database, collection, selected.IdentityFilter, Limit: 1));
        if (page.Documents.Count != 1) throw new InvalidOperationException(LocalizationViewModel.Current.Resolve("editDocumentUnavailable"));
        return new(_workspace, profile, database, collection, new ResultDocumentViewModel(page.Documents[0], 0, representation), operation);
    }

    public IAutocompleteService Autocomplete { get; set; } = new AutocompleteService();
    /// <summary>Assigned by the workspace composition root; null keeps isolated design-time tabs functional.</summary>
    public ICompletionProvider? TraditionalCompletion { get; set; }
    /// <summary>
    /// Assigned by the workspace composition root. Reads the pipeline input shape without I/O (<see cref="MetadataAccess.Peek"/>).
    /// Must return the same cached instance while the underlying schema is unchanged: <see cref="CompletionContextCache"/>
    /// compares it by reference, so a freshly built instance on every call would defeat the context cache.
    /// </summary>
    public Func<CatalogScope, CollectionSchema?>? PipelineInputSchema { get; set; }
    /// <summary>
    /// Single, stateless dispatcher instance supplied by the workspace composition root. Immutable and shared, so
    /// <c>EditorKeyDown</c> reuses it for every key event of this tab instead of allocating one per keystroke.
    /// </summary>
    public EditorCommandDispatcher Commands { get; set; } = new(EditorKeyBindings.Resolve(null));
    /// <summary>
    /// Effective gestures behind <see cref="Commands"/>, supplied together with it. Kept only so UI text can show the
    /// shortcut actually bound to a command (see <see cref="GestureText"/>) instead of a fixed default that a rebind
    /// would leave wrong; the dispatcher itself never needs to enumerate its own bindings to match a key event.
    /// </summary>
    public IReadOnlyDictionary<string, IReadOnlyList<EditorKeyGesture>> Shortcuts { get; set; } = EditorKeyBindings.Resolve(null);
    /// <summary>
    /// First effective gesture bound to <paramref name="commandId"/>, written the way the shortcut table of
    /// <c>docs/MVP/04-design-system.md</c> writes it ("Ctrl+Espaço", "↑", "Esc"); empty when unbound. The canonical
    /// <see cref="EditorKeyGesture.ToString"/> is the persistence format and stays untouched: only this display
    /// projection is localized, so a rebind still shows the gesture that actually works.
    /// </summary>
    public string GestureText(string commandId) =>
        Shortcuts.TryGetValue(commandId, out var gestures) && gestures.Count > 0 ? DisplayText(gestures[0]) : "";

    private static string DisplayText(EditorKeyGesture gesture)
    {
        var text = gesture.ToString();
        var separator = text.LastIndexOf('+');
        // "Ctrl++" binds the plus sign: its key token is the final '+', not the separator before it.
        if (separator == text.Length - 1 && text.Length > 1) separator = text.LastIndexOf('+', separator - 1);
        var modifiers = separator <= 0 ? "" : text[..(separator + 1)];
        var key = separator < 0 ? text : text[(separator + 1)..];
        return modifiers + key switch
        {
            "Up" => "↑",
            "Down" => "↓",
            "Left" => "←",
            "Right" => "→",
            "Escape" => "Esc",
            "Space" => T("spaceKey"),
            "PageUp" => T("pageUpKey"),
            "PageDown" => T("pageDownKey"),
            _ => key
        };
    }
    /// <summary>Raised only when a metadata cache change can affect this tab's captured completion scope.</summary>
    public event EventHandler? TraditionalCompletionRefreshRequested;

    public void NotifyMetadataChanged(MetadataChangedEventArgs change)
    {
        ArgumentNullException.ThrowIfNull(change);
        var profile = Profile;
        if (profile is null || profile.Id != change.ProfileId) return;
        if (change.Key is { } key)
        {
            if (key.Connection.ProfileId != profile.Id) return;
            if (key.Database.Length > 0 && !string.Equals(key.Database, Database, StringComparison.Ordinal)) return;
            if (key.Collection.Length > 0 && Collection.Length > 0 && !string.Equals(key.Collection, Collection, StringComparison.Ordinal)) return;
        }
        TraditionalCompletionRefreshRequested?.Invoke(this, EventArgs.Empty);
    }
    private readonly WorkspaceTraditionalCompletion _traditional = new();

    /// <summary>Cancels the traditional list request in flight for this tab, if any. Safe to call when none is pending.</summary>
    public void CancelTraditionalCompletion() => _traditional.Cancel();

    public async Task<TraditionalCompletionResult> GetTraditionalCompletionsAsync(string text, int caret, CancellationToken token, CompletionTrigger trigger = CompletionTrigger.Invoked)
    {
        var snapshot = _traditional.CreateSnapshot(text);
        return await GetTraditionalCompletionsAsync(snapshot, caret, token, trigger);
    }

    public async Task<TraditionalCompletionResult> GetTraditionalCompletionsAsync(ITextSnapshot snapshot, int caret, CancellationToken token, CompletionTrigger trigger = CompletionTrigger.Invoked)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var provider = TraditionalCompletion;
        if (provider is null) return new([], false);
        token.ThrowIfCancellationRequested();
        var profile = Profile;
        var scope = profile is null ? null : new CatalogScope(ConnectionIdentity.From(profile), Database, Collection);
        return await _traditional.GetAsync(snapshot, caret, trigger, provider, scope, key => PipelineInputSchema?.Invoke(key), token);
    }

    /// <summary>
    /// Sinal de uso da sessão, fornecido pelo workspace e compartilhado entre abas. Nulo em abas isoladas de projeto
    /// ou de teste, caso em que o aceite simplesmente não registra nada.
    /// </summary>
    public CompletionUsageTracker? CompletionUsage { get; set; }

    /// <summary>
    /// Registra que uma sugestão foi aceita. Sem conexão, coleção ou forma resolvidas a chave não é construível e o
    /// aceite não gera sinal algum — nunca uma chave sintética, que misturaria estatística de posições diferentes.
    /// </summary>
    public void RecordCompletionAccepted(CompletionContext? context, string symbolId)
    {
        if (CompletionUsage is not { } tracker || context is null) return;
        if (CompletionRanker.TryCreateUsageKey(context, symbolId, out var key)) tracker.RecordAccepted(key);
    }

    /// <summary>
    /// Registra que o aceite foi desfeito. O próprio rastreador decide se o undo veio dentro da janela curta que
    /// caracteriza arrependimento; fora dela a chamada não tem efeito.
    /// </summary>
    public void RecordCompletionUndone(CompletionContext? context, string symbolId)
    {
        if (CompletionUsage is not { } tracker || context is null) return;
        if (CompletionRanker.TryCreateUsageKey(context, symbolId, out var key)) tracker.RecordUndone(key);
    }

    /// <summary>Releases this tab's own cancellation scope; never touches another tab's requests.</summary>
    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try { Cancel(); }
        finally
        {
            _traditional.Dispose();
            _prefixCache.Dispose();
        }
    }

    public Func<ConsoleWriteConfirmation, CancellationToken, Task<bool>> ConfirmConsoleWrite { get; set; } = (_, _) => Task.FromResult(false);
    public ObservableCollection<ConsoleHistoryEntry> ConsoleHistory => _history.ConsoleHistory;
    public ObservableCollection<LocalizedConsoleHistoryItem> LocalizedConsoleHistory => _history.LocalizedConsoleHistory;
    public ObservableCollection<ConsoleResultSet> ConsoleResults { get; } = [];
    public ObservableCollection<LocalizedConsoleResultItem> LocalizedConsoleResults { get; } = [];
    [ObservableProperty] private ConsoleResultSet? _selectedConsoleResult;
    [ObservableProperty] private ConsoleHistoryEntry? _selectedConsoleHistory;
    [ObservableProperty] private LocalizedConsoleResultItem? _selectedLocalizedConsoleResult;
    [ObservableProperty] private LocalizedConsoleHistoryItem? _selectedLocalizedConsoleHistory;

    partial void OnSelectedLocalizedConsoleHistoryChanged(LocalizedConsoleHistoryItem? value) => SelectedConsoleHistory = value?.Entry;
    partial void OnSelectedConsoleHistoryChanged(ConsoleHistoryEntry? value)
    {
        var item = LocalizedConsoleHistory.FirstOrDefault(candidate => ReferenceEquals(candidate.Entry, value) || candidate.Entry.Id == value?.Id);
        if (!ReferenceEquals(SelectedLocalizedConsoleHistory, item)) SelectedLocalizedConsoleHistory = item;
    }
    partial void OnSelectedLocalizedConsoleResultChanged(LocalizedConsoleResultItem? value) => SelectedConsoleResult = value?.Result;
    partial void OnSelectedConsoleResultChanged(ConsoleResultSet? value)
    {
        var item = LocalizedConsoleResults.FirstOrDefault(candidate => ReferenceEquals(candidate.Result, value));
        if (!ReferenceEquals(SelectedLocalizedConsoleResult, item)) SelectedLocalizedConsoleResult = item;
        if (_resultState.IsConsole) ShowSetDocuments(_resultState.FindSet(value));
    }
    public bool IsConsole => Mode == "Console";
    public ConsoleStatement GetConsoleStatement(int caret) => _workspace.GetConsoleStatement(Text, caret);

    /// <summary>
    /// Gerador determinístico da sugestão automática, atribuído pela composição do workspace. Nulo em abas isoladas
    /// (design-time ou teste), caso em que o ghost simplesmente não tem origem contextual.
    /// </summary>
    public ICompletionProvider? InlinePreemptiveCompletion { get; set; }

    private readonly WorkspaceInlineCompletion _inline = new();

    /// <summary>
    /// Sugestão automática com identidade e versão próprias da aba. Preferir o snapshot original
    /// do editor para reaproveitar a linhagem de versões e os tokens já analisados.
    /// </summary>
    public Task<InlineCompletionSuggestion?> GetInlineCompletionAsync(string text, int caret, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(text);
        return GetInlineCompletionAsync(_inline.CreateSnapshot(text), caret, token);
    }

    /// <summary>Captura a sugestão automática da aba usando apenas metadados já disponíveis no cache.</summary>
    public async Task<InlineCompletionSuggestion?> GetInlineCompletionAsync(ITextSnapshot snapshot, int caret, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (InlinePreemptiveCompletion is not { } provider) return null;
        token.ThrowIfCancellationRequested();
        var profile = Profile;
        var scope = profile is null ? null : new CatalogScope(ConnectionIdentity.From(profile), Database, Collection);
        var capturedCaret = Math.Clamp(caret, 0, snapshot.Length);
        var inputSchema = scope is null ? null : PipelineInputSchema?.Invoke(scope);
        return await _inline.GetAsync(snapshot, capturedCaret, scope, inputSchema, provider, token);
    }

    public Func<IReadOnlyList<EsilvaSoft.KapibaraStudio.Autocomplete.Core.SyntaxHighlighting.SyntaxNamespace>> KnownSyntaxNamespaces { get; set; } = () => [];
    public void RefreshSyntaxContext() => OnPropertyChanged("SyntaxContext");
    public EsilvaSoft.KapibaraStudio.Autocomplete.Core.SyntaxHighlighting.SyntaxContext CaptureSyntaxContext() =>
        new(KnownSyntaxNamespaces().Append(new(Profile?.Name ?? "", Database, Collection)).Distinct().ToArray(), Profile?.Name ?? "", Database, Collection);
    public Func<IReadOnlyList<string>> KnownAutocompleteNames { get; set; } = () => [];
    public IReadOnlyList<string> GetObservedCompletionFields(string prefix)
    {
        var target = MongoCompletionTarget.Resolve(prefix, CaptureSyntaxContext());
        // A bare field prefix has no query path; use an unambiguous result source in this tab's current destination.
        if (target is null && prefix.All(c => char.IsLetterOrDigit(c) || c is '_' or '$'))
        {
            var origins = ResultSets.Select(set => set.Origin).Where(origin => origin.Profile == Profile && origin.Database == Database && origin.HasCollection)
                .Select(origin => new EsilvaSoft.KapibaraStudio.Autocomplete.Core.SyntaxHighlighting.SyntaxNamespace(origin.Profile!.Name, origin.Database!, origin.Collection!)).Distinct().ToArray();
            if (origins.Length == 1) target = origins[0];
        }
        IReadOnlyList<string> Observed(string collection)
        {
            if (!Autocomplete.Settings.UseResultPanelContext || target is null || collection.Length == 0) return [];
            return _observedCompletionFields.Get(_resultState.Sets, Profile, target.Connection, target.Database, collection);
        }
        var fields = Observed(target?.Collection ?? "");
        return Autocomplete.Settings.UseEditorContext ? AggregationFieldInference.Infer(prefix, fields, Observed) : fields;
    }
    private readonly WorkspaceObservedCompletionFields _observedCompletionFields = new();

    public AutocompleteRequest CaptureAutocompleteRequest(string text, int caret)
    {
        var started = System.Diagnostics.Stopwatch.GetTimestamp();
        var settings = Autocomplete.Settings;
        var fields = GetObservedCompletionFields(text[..Math.Clamp(caret, 0, text.Length)]);
        var names = KnownAutocompleteNames().Concat(new[] { Profile?.Name ?? "", Database, Collection }).ToArray();
        var history = ConsoleHistory.Where(entry => entry.ProfileId == Profile?.Id && entry.Database == Database)
            .OrderByDescending(entry => entry.ExecutedAt).Take(3).Select(entry => entry.Script).ToArray();
        var language = "Mongo Console JavaScript";
        var request = AutocompleteContextBuilder.Build(new(text, caret, language,
            InputJson, fields, names, history, FilePath), settings);
        EsilvaSoft.KapibaraStudio.Autocomplete.Core.AutocompleteMetrics.ContextBuildDuration.Record(
            System.Diagnostics.Stopwatch.GetElapsedTime(started).TotalMilliseconds, new KeyValuePair<string, object?>("pipeline", "legacy"));
        var session = CapturePrefixCacheSession(language);
        return request with { PrefixCacheSessionKey = session.Key, PrefixCacheSessionLifetime = session.Lifetime };
    }
}
