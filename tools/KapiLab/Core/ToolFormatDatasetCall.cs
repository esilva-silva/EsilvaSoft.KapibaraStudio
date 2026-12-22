namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// One call as the model writes it; the handler's own argument check decides it. <paramref name="Tool"/> overrides the
/// example's tool (an invented name gets the UnknownTool correction).
/// </summary>
internal sealed record ToolFormatDatasetCall(string Arguments, string? Tool = null);
