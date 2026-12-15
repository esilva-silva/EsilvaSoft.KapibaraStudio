namespace EsilvaSoft.KapibaraStudio.Desktop;

/// <summary>Docked or replacing placement of the open panel and the explorer width that goes with it.</summary>
internal readonly record struct AgentPanelPlacement(bool Overlay, double ExplorerWidth, double PanelWidth);
