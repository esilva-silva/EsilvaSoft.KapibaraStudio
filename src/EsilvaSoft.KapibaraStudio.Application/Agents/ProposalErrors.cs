namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Typed refusals of <c>propose_file_edit</c>; safe to return to the model (no path or text).</summary>
internal static class ProposalErrors
{
    public const string NoWorkspace = "NoWorkspace";
    public const string InvalidPath = "InvalidPath";
    public const string OutsideWorkspace = "OutsideWorkspace";
    public const string Excluded = "Excluded";
    public const string TargetNotPermitted = "TargetNotPermitted";
    public const string ActiveFileNotAttached = "ActiveFileNotAttached";
    public const string ActiveFileSnapshotMismatch = "ActiveFileSnapshotMismatch";
    public const string NotFound = "NotFound";
    public const string FileTooLarge = "FileTooLarge";
    public const string NotText = "NotText";
    /// <summary>old_text absent, ambiguous, no resulting change, or not mappable past a redacted line.</summary>
    public const string EditNotApplicable = "EditNotApplicable";
    public const string RedactionMarkerIntroduced = "RedactionMarkerIntroduced";
    public const string TargetUnavailable = "TargetUnavailable";
    public const string BaseChanged = "BaseChanged";
    public const string ProposalRejected = "ProposalRejected";
}
