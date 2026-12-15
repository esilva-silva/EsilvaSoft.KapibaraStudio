namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

public sealed record SnapdragonProvisionedPackage(string Repository, string? Path, bool Completed, bool Cancelled, string? Error);
