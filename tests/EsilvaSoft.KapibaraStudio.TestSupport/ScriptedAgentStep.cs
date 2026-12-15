using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Testing;

/// <summary>Uma geração do roteiro: pedaços entregues em ordem, com falha ou retenção opcionais.</summary>
internal sealed record ScriptedAgentStep(params GeneratedChunk[] Chunks)
{
    public Exception? Failure { get; init; }
    /// <summary>Depois de entregar os pedaços, espera o cancelamento em vez de concluir a geração.</summary>
    public bool HoldAtEnd { get; init; }
}
