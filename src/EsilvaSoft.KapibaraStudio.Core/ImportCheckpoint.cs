using System.Security.Cryptography;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>Durable import receipt without source data, credentials, URI or raw file path.</summary>
public sealed record ImportCheckpoint(
    int Version,
    Guid Id,
    ImportCheckpointKind Kind,
    Guid ProfileId,
    Guid? SourceGenerationId,
    string SourcePathSha256,
    string SourceSha256,
    string PlanSha256,
    string TargetDatabase,
    string? TargetCollection,
    long ProcessedDocuments,
    long TotalDocuments,
    long InsertedDocuments,
    long ModifiedDocuments,
    long IgnoredDocuments,
    ImportCheckpointState State,
    DateTimeOffset UpdatedAtUtc)
{
    public const int CurrentVersion = 1;

    public ImportCheckpoint Validate()
    {
        if (Version != CurrentVersion || Id == Guid.Empty || ProfileId == Guid.Empty
            || !Enum.IsDefined(Kind) || !Enum.IsDefined(State)
            || !ValidHash(SourcePathSha256) || !ValidHash(SourceSha256) || !ValidHash(PlanSha256)
            || string.IsNullOrWhiteSpace(TargetDatabase) || TargetDatabase.Contains('\0')
            || (Kind == ImportCheckpointKind.StandaloneFile) != !string.IsNullOrWhiteSpace(TargetCollection)
            || TargetCollection?.Contains('\0') == true
            || ProcessedDocuments < 0 || TotalDocuments < 0 || ProcessedDocuments > TotalDocuments
            || InsertedDocuments < 0 || ModifiedDocuments < 0 || IgnoredDocuments < 0
            || (decimal)InsertedDocuments + ModifiedDocuments + IgnoredDocuments > ProcessedDocuments
            || State == ImportCheckpointState.Prepared && ProcessedDocuments != 0
            || UpdatedAtUtc == default)
            throw new InvalidDataException("Checkpoint de importação inválido ou incompatível.");
        return this;
    }

    private static bool ValidHash(string? value) => value is { Length: 64 }
        && value.All(Uri.IsHexDigit);
}
