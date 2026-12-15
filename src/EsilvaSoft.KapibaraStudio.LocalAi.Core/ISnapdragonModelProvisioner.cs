namespace EsilvaSoft.KapibaraStudio.LocalAi.Core;

public interface ISnapdragonModelProvisioner
{
    void SetLocalization(Func<string, string> localize) { }
    Task<SnapdragonProvisioningReport> ProvisionAsync(string modelsDirectory, bool retry = false, CancellationToken cancellationToken = default);
}
