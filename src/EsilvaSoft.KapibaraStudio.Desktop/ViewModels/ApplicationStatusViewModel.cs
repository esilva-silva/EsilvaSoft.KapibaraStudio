using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Application;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed partial class ApplicationStatusViewModel : ObservableObject, IDisposable
{
    private readonly IApplicationOperationService _operations;
    private readonly SynchronizationContext? _context = SynchronizationContext.Current;
    private readonly Timer _expiry;
    private Guid? _selectedId;
    private Guid? _lastTerminalId;
    private bool _terminalVisible;
    private bool _disposed;
    [ObservableProperty] private string _description = LocalizationViewModel.Current.Resolve("statusReady");
    [ObservableProperty] private string _additional = "";
    [ObservableProperty] private string _state = LocalizationViewModel.Current.Resolve("statusReady");
    [ObservableProperty] private bool _isRunning;
    [ObservableProperty] private bool _isIndeterminate;
    [ObservableProperty] private bool _canCancel;
    [ObservableProperty] private double _progress;
    [ObservableProperty] private string _progressLabel = "";

    public ApplicationStatusViewModel(IApplicationOperationService operations)
    {
        _operations = operations;
        _expiry = new Timer(_ => Dispatch(Expire), null, Timeout.Infinite, Timeout.Infinite);
        _operations.Changed += Changed;
        Refresh();
    }

    private void Dispatch(Action action) { if (_disposed) return; if (_context is null) action(); else _context.Post(_ => { if (!_disposed) action(); }, null); }
    private void Changed(object? sender, EventArgs args) => Dispatch(Refresh);
    internal void RefreshLanguage() => Refresh();

    private void Refresh()
    {
        if (_disposed) return;
        var active = _operations.ActiveOperations;
        var current = active.Count == 0 ? null : active[0];
        IsRunning = current is not null;
        Additional = active.Count > 1 ? LocalizationViewModel.Current.Format("additionalOperations", active.Count - 1) : "";
        CanCancel = current?.CanCancel == true;
        _selectedId = current?.Id;
        IsIndeterminate = current?.IsIndeterminate == true;
        Progress = current?.Progress ?? 0;
        ProgressLabel = current?.Progress is { } percentValue ? $"{percentValue:F0}%" : "";
        if (current is not null)
        {
            _expiry.Change(Timeout.Infinite, Timeout.Infinite);
            State = LocalizationViewModel.Current.Resolve("statusRunning");
            Description = Describe(current);
            return;
        }

        if (_operations.LastCompleted is { } terminal)
        {
            if (terminal.Id != _lastTerminalId)
            {
                _lastTerminalId = terminal.Id;
                _terminalVisible = true;
                _expiry.Change(TimeSpan.FromSeconds(6), Timeout.InfiniteTimeSpan);
            }
            if (_terminalVisible)
            {
                State = LocalizationViewModel.Current.Resolve(terminal.Status switch
                {
                    ApplicationOperationStatus.Success => "statusSuccess",
                    ApplicationOperationStatus.Error => "statusError",
                    ApplicationOperationStatus.Cancelled => "statusCancelled",
                    _ => "statusWarning"
                });
                Description = Describe(terminal);
                return;
            }
        }

        ShowReady();
    }

    private static string Describe(ApplicationOperation operation)
    {
        var localize = LocalizationViewModel.Current;
        if (operation.WorkspaceCompletionText is { } completion)
            return $"{localize.Resolve(completion.StatusKey)} — {completion.ProfileName} › {completion.Database}";
        if (operation.DescriptionSource is not { } source) return operation.Description;
        return localize.ResolveOperationText(source) +
            (operation.DescriptionSuffixSource is { } suffix ? localize.ResolveOperationText(suffix) : "");
    }

    private void ShowReady()
    {
        State = LocalizationViewModel.Current.Resolve("statusReady");
        Description = State;
    }

    private void Expire()
    {
        _expiry.Change(Timeout.Infinite, Timeout.Infinite);
        _terminalVisible = false;
        if (!IsRunning) ShowReady();
    }

    [RelayCommand] private void Cancel() { if (_selectedId is { } id) _operations.Cancel(id); }
    public void Dispose() { _disposed = true; _operations.Changed -= Changed; _expiry.Change(Timeout.Infinite, Timeout.Infinite); _expiry.Dispose(); }
}
