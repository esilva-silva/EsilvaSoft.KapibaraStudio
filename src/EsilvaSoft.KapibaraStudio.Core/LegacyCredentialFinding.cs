namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>Only the persisted profile identity and a fixed classification leave the repository.</summary>
public sealed record LegacyCredentialFinding(Guid ProfileId, LegacyCredentialCategory Category);
