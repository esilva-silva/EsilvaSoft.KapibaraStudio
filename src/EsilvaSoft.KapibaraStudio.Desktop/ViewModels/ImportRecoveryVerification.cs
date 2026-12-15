using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed record ImportRecoveryVerification(ConnectionProfile Profile, Guid? GenerationId,
    Guid CheckpointId, string Signature, ImportRestartDecision Decision);
