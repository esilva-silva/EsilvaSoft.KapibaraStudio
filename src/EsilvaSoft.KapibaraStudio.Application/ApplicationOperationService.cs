namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Independent cancellation and immutable snapshots; subscribers marshal notifications to their UI dispatcher.</summary>
public sealed class ApplicationOperationService : IApplicationOperationService
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, ApplicationOperationScope> _active = [];
    private ApplicationOperation? _lastCompleted;
    public event EventHandler? Changed;
    public IReadOnlyList<ApplicationOperation> ActiveOperations
    {
        get { lock (_gate) return _active.Values.Select(s => s.Snapshot).OrderByDescending(s => s.Priority).ThenBy(s => s.StartedAt).ToArray(); }
    }
    public ApplicationOperation? LastCompleted { get { lock (_gate) return _lastCompleted; } }

    public ApplicationOperationScope Begin(string description, ApplicationOperationPriority priority = ApplicationOperationPriority.Normal,
        bool canCancel = true, CancellationToken cancellationToken = default) =>
        BeginCore(description, null, priority, canCancel, cancellationToken);

    public ApplicationOperationScope Begin(string description, string descriptionSource, ApplicationOperationPriority priority,
        bool canCancel = true, CancellationToken cancellationToken = default) =>
        BeginCore(description, descriptionSource, priority, canCancel, cancellationToken);

    private ApplicationOperationScope BeginCore(string description, string? descriptionSource, ApplicationOperationPriority priority,
        bool canCancel, CancellationToken cancellationToken)
    {
        var scope = new ApplicationOperationScope(this, description, descriptionSource, priority, canCancel, cancellationToken);
        lock (_gate) _active.Add(scope.Snapshot.Id, scope);
        try
        {
            Changed?.Invoke(this, EventArgs.Empty);
            return scope;
        }
        catch
        {
            // No caller received the scope. Roll back registration without notifying the failed subscriber again.
            lock (_gate) _active.Remove(scope.Snapshot.Id);
            scope.Dispose();
            throw;
        }
    }

    public void Cancel(Guid id)
    {
        ApplicationOperationScope? scope;
        lock (_gate) _active.TryGetValue(id, out scope);
        scope?.Cancel();
    }

    internal void PublishProgress(ApplicationOperation progress)
    {
        lock (_gate)
        {
            if (!_active.TryGetValue(progress.Id, out var scope) || !ReferenceEquals(scope.Snapshot, progress)) return;
        }
        Changed?.Invoke(this, EventArgs.Empty);
    }

    internal void Complete(ApplicationOperationScope scope, ApplicationOperationStatus? status,
        string? description, string? descriptionSuffixSource, WorkspaceOperationCompletionText? workspaceCompletionText = null)
    {
        // Always acquire the registry before a scope. ActiveOperations must never contain a terminal snapshot.
        lock (_gate)
        {
            if (!_active.Remove(scope.Snapshot.Id)) return;
            _lastCompleted = scope.Finish(status, description, descriptionSuffixSource, workspaceCompletionText);
        }
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
