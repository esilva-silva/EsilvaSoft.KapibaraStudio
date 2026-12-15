namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;


public sealed record SnapdragonProvisioningReport(bool Eligible, IReadOnlyList<SnapdragonProvisionedPackage> Packages, string? Error = null);
