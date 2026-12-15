namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>Workspace folder usage and exclusion globs (matched against paths relative to the workspace, with <c>/</c>).</summary>
public sealed record AgentWorkspacePermissions
{
    public static IReadOnlyList<string> DefaultExclusions { get; } = [".env", "*.pem", "*.key", "**/secrets/**"];

    /// <summary>Use the folder opened in the Files panel as the agent workspace.</summary>
    public bool UseFilesFolder { get; init; } = true;

    /// <summary>
    /// Globs excluded from attachments and native reads. A pattern without <c>/</c> matches the file name in any folder;
    /// <c>*</c> never crosses <c>/</c>; <c>**</c> crosses folders; <c>?</c> is one character. Case-insensitive.
    /// </summary>
    public IReadOnlyList<string> Exclusions { get; init; } = DefaultExclusions;

    /// <summary>
    /// Exclusions to enforce: a missing (null) list falls back to <see cref="DefaultExclusions"/>, never to "nothing
    /// excluded". Null items are kept so validation fails closed.
    /// </summary>
    public IReadOnlyList<string> EffectiveExclusions => Exclusions ?? DefaultExclusions;
}
