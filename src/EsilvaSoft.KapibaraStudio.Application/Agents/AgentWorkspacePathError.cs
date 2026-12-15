namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Typed reason a path was refused. Codes are safe to show; they never embed the path.</summary>
public enum AgentWorkspacePathError
{
    None = 0,

    /// <summary>No usable workspace folder (missing, relative or not an existing directory).</summary>
    NoWorkspace,

    /// <summary>Empty, malformed or not normalizable.</summary>
    InvalidPath,

    /// <summary>
    /// A segment could alias another file: an NTFS alternate data stream (<c>:</c>), an 8.3 short name (<c>~</c>
    /// followed by a digit) or a trailing dot/space (Windows strips them). Refused on every platform so exclusions
    /// cannot be bypassed through an alias.
    /// </summary>
    UnsafePath,

    /// <summary>Not strictly inside the workspace folder after full-path normalization.</summary>
    OutsideWorkspace,

    /// <summary>A symbolic link or junction is traversed: its target cannot be proven to be inside the workspace.</summary>
    LinkTraversal,

    /// <summary>Matches a workspace exclusion glob.</summary>
    Excluded,

    /// <summary>An exclusion glob is invalid; every path is refused (fail closed).</summary>
    InvalidExclusion,
}
