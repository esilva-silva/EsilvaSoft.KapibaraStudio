using EsilvaSoft.KapibaraStudio.Operations.Abstractions;

namespace EsilvaSoft.KapibaraStudio.Application;

public sealed class ApplicationOperationScope : IDisposable, IOperationProgress
{
    private readonly ApplicationOperationService _owner;
    private readonly CancellationTokenSource _cancellation;
    private readonly object _gate = new();
    private ApplicationOperation _snapshot;
    private long _lastProgress;
    private bool _disposed;
    public ApplicationOperation Snapshot { get { lock (_gate) return _snapshot; } }
    public CancellationToken Token { get; }

    internal ApplicationOperationScope(ApplicationOperationService owner, string description, string? descriptionSource, ApplicationOperationPriority priority, bool canCancel, CancellationToken token)
    {
        _owner = owner;
        _cancellation = CancellationTokenSource.CreateLinkedTokenSource(token);
        Token = _cancellation.Token;
        _snapshot = new(Guid.NewGuid(), description, null, canCancel, ApplicationOperationStatus.Running, priority, DateTimeOffset.UtcNow)
            { DescriptionSource = descriptionSource };
    }

    void IOperationProgress.Report(long completed, long total) => Report(completed, total);

    public void Report(long completed, long total, string? description = null)
    {
        ApplicationOperation progress;
        lock (_gate)
        {
            if (_snapshot.Status != ApplicationOperationStatus.Running) return;
            var reachedEnd = total > 0 && completed >= total && _snapshot.Progress != 100;
            if (!reachedEnd && Environment.TickCount64 - _lastProgress < 100) return;
            _lastProgress = Environment.TickCount64;
            _snapshot = _snapshot with { Description = description ?? _snapshot.Description,
                DescriptionSource = description is null ? _snapshot.DescriptionSource : null,
                Progress = total > 0 ? Math.Clamp(100d * completed / total, 0, 100) : null };
            progress = _snapshot;
        }
        _owner.PublishProgress(progress);
    }

    public void Complete(ApplicationOperationStatus status = ApplicationOperationStatus.Success, string? description = null) =>
        Complete(status, description, null);

    internal void Complete(ApplicationOperationStatus status, string? description, string? descriptionSuffixSource,
        WorkspaceOperationCompletionText? text = null)
    {
        if (status is ApplicationOperationStatus.Idle or ApplicationOperationStatus.Running) throw new ArgumentOutOfRangeException(nameof(status));
        _owner.Complete(this, status, description, descriptionSuffixSource, text);
    }

    public void CompleteWorkspaceExecution(ApplicationOperationStatus status, string description, WorkspaceOperationCompletionText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        Complete(status, description, null, text);
    }

    internal ApplicationOperation Finish(ApplicationOperationStatus? status, string? description, string? descriptionSuffixSource,
        WorkspaceOperationCompletionText? workspaceCompletionText)
    {
        lock (_gate)
        {
            _snapshot = _snapshot with
            {
                Status = status ?? (Token.IsCancellationRequested ? ApplicationOperationStatus.Cancelled : ApplicationOperationStatus.Warning),
                Description = description ?? _snapshot.Description, CanCancel = false,
                DescriptionSource = description is null || descriptionSuffixSource is not null ? _snapshot.DescriptionSource : null,
                DescriptionSuffixSource = descriptionSuffixSource,
                WorkspaceCompletionText = workspaceCompletionText
            };
            return _snapshot;
        }
    }

    internal void Cancel()
    {
        lock (_gate)
        {
            if (_disposed || !_snapshot.CanCancel) return;
            // Schedule callbacks: a driver callback must never block the status-bar click.
            _ = _cancellation.CancelAsync();
        }
    }

    public void Dispose()
    {
        try
        {
            _owner.Complete(this, null, null, null);
        }
        finally
        {
            lock (_gate)
            {
                if (!_disposed)
                {
                    _disposed = true;
                    _cancellation.Dispose();
                }
            }
        }
    }
}
