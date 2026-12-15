using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed record CredentialMigrationPreparation(
    CredentialMigrationPreparationStatus Status,
    Guid ProfileId,
    SecretReference? Reference = null,
    string? OriginalUri = null,
    string? RedactedUri = null,
    Guid? SourceGenerationId = null);
