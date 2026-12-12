using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>
/// Layout kept between runs: main window size, last chosen result presentation and agent panel width. The explorer
/// width, editor/results ratio and active sidebar live with the other workspace preferences.
/// </summary>
public sealed partial class WorkspaceViewModel
{
    private WindowPreferences? _windowLayout;
    private ResultViewMode _resultView = ResultViewMode.Json;

    /// <summary>Window size restored from the session (null until a session with it is loaded).</summary>
    public WindowPreferences? WindowLayout => _windowLayout;

    /// <summary>Raised after <see cref="InitializeAsync"/> restored <see cref="WindowLayout"/>, before the panels.</summary>
    public event EventHandler? WindowLayoutRestored;

    /// <summary>Last result presentation chosen in any tab; restored and new tabs start with it.</summary>
    public ResultViewMode ResultView => _resultView;

    /// <summary>Agent panel width restored from the session, or null for the default.</summary>
    public double? AgentPanelWidth => _agentPanelPreferences?.PanelWidth;

    /// <summary>True while the session restores the agent panel (not an explicit opening by the user).</summary>
    public bool IsRestoringAgentPanel => _restoringAgentPanel;

    private void RestoreLayoutPreferences(WorkspacePreferences preferences)
    {
        _windowLayout = preferences.Window;
        _resultView = preferences.ResultView == ResultViewPreference.Tree ? ResultViewMode.Tree : ResultViewMode.Json;
        WindowLayoutRestored?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Records the normal window size and the maximized state chosen by the user.</summary>
    public void RecordWindowLayout(double width, double height, bool isMaximized)
    {
        if (!double.IsFinite(width) || !double.IsFinite(height) || width <= 0 || height <= 0) return;
        var layout = new WindowPreferences
        {
            Width = Math.Min(Math.Round(width), WindowPreferences.MaximumDimension),
            Height = Math.Min(Math.Round(height), WindowPreferences.MaximumDimension),
            IsMaximized = isMaximized,
        };
        if (layout == _windowLayout) return;
        _windowLayout = layout;
        ScheduleSave();
    }

    /// <summary>Records the agent panel width after the user resized it.</summary>
    public void RecordAgentPanelWidth(double width)
    {
        if (!double.IsFinite(width) || width <= 0) return;
        width = Math.Round(width);
        if (_agentPanelPreferences?.PanelWidth == width) return;
        _agentPanelPreferences = (_agentPanelPreferences ?? new AgentPanelPreferences()) with { PanelWidth = width };
        ScheduleSave();
    }

    private void OnTabResultViewChosen(object? sender, ResultViewMode mode)
    {
        if (_resultView == mode) return;
        // Open tabs keep their own choice; restored and new tabs start with the last one.
        _resultView = mode;
        ScheduleSave();
    }

    private static string? SerializeResultView(ResultViewMode mode) =>
        mode == ResultViewMode.Tree ? ResultViewPreference.Tree : null;
}
