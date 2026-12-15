using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

public enum LocalAgentUnavailableReason
{
    None,
    /// <summary>Modo básico ou assistente local desabilitado nas preferências: nenhuma inferência é permitida.</summary>
    Disabled,
    NoModelConfigured,
    /// <summary>A pasta selecionada não existe, não é um pacote utilizável ou não declara o contrato de proposta FIM.</summary>
    ModelMissingOrInvalid,
    /// <summary>O pacote declara um <c>agentContract</c> que esta versão não conhece; o prompt vigente não é aplicado a ele.</summary>
    AgentContractUnsupported,
    /// <summary>The agent model is a DirectML profile, but this system has no DirectML GPU budget (Linux, no compatible GPU).</summary>
    DirectMlUnavailable,
    /// <summary>The chosen agent profile, or any published one, is not installed.</summary>
    ProfileNotInstalled,
    /// <summary>No installed agent profile fits the GPU budget and the available memory, even with a smaller context.</summary>
    InsufficientGpuMemory,
}
