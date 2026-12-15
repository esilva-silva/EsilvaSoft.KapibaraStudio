using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Core;

public sealed record IndexBuildProgress(
    IReadOnlyList<string> IndexNames,
    string? Message,
    string? Done,
    string? Total,
    string? ObservedCommitQuorum,
    bool CommitQuorumWasSpecified);
