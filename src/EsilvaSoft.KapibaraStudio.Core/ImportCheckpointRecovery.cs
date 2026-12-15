using System.Security.Cryptography;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>Only authorizes an explicit restart from zero, never skipping already reported batches.</summary>
public static class ImportCheckpointRecovery
{
    public static string Sha256OfText(string value) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    public static ImportRestartDecision Evaluate(
        ImportCheckpoint checkpoint,
        Guid profileId,
        Guid? sourceGenerationId,
        string sourcePathSha256,
        string sourceSha256,
        string planSha256,
        bool targetIsEmpty)
    {
        checkpoint.Validate();
        if (checkpoint.ProfileId != profileId || checkpoint.SourceGenerationId != sourceGenerationId)
            return new(false, "profile-changed");
        if (!string.Equals(checkpoint.SourcePathSha256, sourcePathSha256, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(checkpoint.SourceSha256, sourceSha256, StringComparison.OrdinalIgnoreCase))
            return new(false, "source-changed");
        if (!string.Equals(checkpoint.PlanSha256, planSha256, StringComparison.OrdinalIgnoreCase))
            return new(false, "plan-changed");
        if (!targetIsEmpty)
            return new(false, "target-not-empty");
        return new(true, "restart-from-beginning");
    }

    public static ImportRestartDecision EvaluateBound(
        ImportCheckpoint checkpoint, ImportCheckpointKind kind, string targetDatabase, string? targetCollection,
        Guid profileId, Guid? sourceGenerationId, string sourcePathSha256, string sourceSha256,
        string planSha256, bool targetIsEmpty)
    {
        checkpoint.Validate();
        if (checkpoint.Kind != kind) return new(false, "kind-changed");
        if (!string.Equals(checkpoint.TargetDatabase, targetDatabase, StringComparison.Ordinal)
            || !string.Equals(checkpoint.TargetCollection, targetCollection, StringComparison.Ordinal))
            return new(false, "destination-changed");
        return Evaluate(checkpoint, profileId, sourceGenerationId, sourcePathSha256, sourceSha256,
            planSha256, targetIsEmpty);
    }
}
