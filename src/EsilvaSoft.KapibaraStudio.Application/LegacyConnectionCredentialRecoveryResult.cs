namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Secret-free counts of one resume pass. Remaining work stays durable and visible.</summary>
public sealed record LegacyConnectionCredentialRecoveryResult(int Completed, int Remaining);
