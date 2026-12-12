using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.Desktop;

/// <summary>
/// Main window size between runs: the normal (restored) size and whether it was maximized. The position is not kept, so
/// the window always opens on a current screen; the size is limited to that screen's working area and the minimum window.
/// </summary>
public partial class MainWindow
{
    private Size? _normalWindowSize;
    private bool _restoringWindowLayout;
    private bool _windowLayoutRecordPending;

    private void ApplyRestoredWindowLayout(WorkspaceViewModel vm)
    {
        if (vm.WindowLayout is not { } layout)
        {
            return;
        }

        _restoringWindowLayout = true;
        try
        {
            var maxWidth = double.PositiveInfinity;
            var maxHeight = double.PositiveInfinity;
            if (Screens.ScreenFromVisual(this) is { } screen && screen.Scaling > 0)
            {
                maxWidth = screen.WorkingArea.Width / screen.Scaling;
                maxHeight = screen.WorkingArea.Height / screen.Scaling;
            }

            var width = Math.Max(MinWidth, Math.Min(layout.Width, maxWidth));
            var height = Math.Max(MinHeight, Math.Min(layout.Height, maxHeight));
            _normalWindowSize = new Size(width, height);
            if (WindowState != WindowState.Normal)
            {
                WindowState = WindowState.Normal;
            }

            Width = width;
            Height = height;
            if (layout.IsMaximized)
            {
                WindowState = WindowState.Maximized;
            }
        }
        finally
        {
            _restoringWindowLayout = false;
        }
    }

    /// <summary>
    /// Records after the platform settles the resize: maximizing can report the new client size before the new state, so
    /// the normal size is read only once both agree.
    /// </summary>
    private void ScheduleWindowLayoutRecord()
    {
        if (_restoringWindowLayout || _windowLayoutRecordPending || WorkspaceModel is null)
        {
            return;
        }

        _windowLayoutRecordPending = true;
        Dispatcher.UIThread.Post(RecordWindowLayout, DispatcherPriority.Background);
    }

    private void RecordWindowLayout()
    {
        _windowLayoutRecordPending = false;
        if (_restoringWindowLayout || WorkspaceModel is not { } vm || ClientSize.Width <= 0 || ClientSize.Height <= 0)
        {
            return;
        }

        switch (WindowState)
        {
            case WindowState.Normal:
                _normalWindowSize = ClientSize;
                vm.RecordWindowLayout(ClientSize.Width, ClientSize.Height, isMaximized: false);
                break;
            case WindowState.Maximized:
                var normal = _normalWindowSize ?? new Size(double.IsFinite(Width) ? Width : ClientSize.Width,
                    double.IsFinite(Height) ? Height : ClientSize.Height);
                vm.RecordWindowLayout(normal.Width, normal.Height, isMaximized: true);
                break;
            default:
                // Minimized and full screen are transient: the next run opens with the last normal/maximized layout.
                break;
        }
    }
}
