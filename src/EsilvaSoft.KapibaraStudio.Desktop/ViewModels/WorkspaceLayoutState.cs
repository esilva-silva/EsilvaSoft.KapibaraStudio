using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>
/// Window bounds and the default result view for new and restored tabs.
/// </summary>
internal sealed class WorkspaceLayoutState
{
    internal WindowPreferences? Window { get; private set; }
    internal ResultViewMode ResultView { get; private set; } = ResultViewMode.Json;
    internal string? PersistedResultView => ResultView == ResultViewMode.Tree ? ResultViewPreference.Tree : null;

    internal void Restore(WorkspacePreferences preferences)
    {
        Window = preferences.Window;
        ResultView = preferences.ResultView == ResultViewPreference.Tree ? ResultViewMode.Tree : ResultViewMode.Json;
    }

    internal bool UpdateWindow(double width, double height, bool isMaximized)
    {
        if (!double.IsFinite(width) || !double.IsFinite(height) || width <= 0 || height <= 0) return false;
        var layout = new WindowPreferences
        {
            Width = Math.Min(Math.Round(width), WindowPreferences.MaximumDimension),
            Height = Math.Min(Math.Round(height), WindowPreferences.MaximumDimension),
            IsMaximized = isMaximized,
        };
        if (layout == Window) return false;
        Window = layout;
        return true;
    }

    internal static AgentPanelPreferences? ResizePanel(AgentPanelPreferences? current, double width)
    {
        if (!double.IsFinite(width) || width <= 0) return null;
        width = Math.Round(width);
        if (current?.PanelWidth == width) return null;
        return (current ?? new AgentPanelPreferences()) with { PanelWidth = width };
    }

    internal bool UpdateResultView(ResultViewMode mode)
    {
        if (ResultView == mode) return false;
        ResultView = mode;
        return true;
    }
}
