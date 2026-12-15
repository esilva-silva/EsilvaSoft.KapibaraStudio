using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.AiContext;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;


/// <summary>Um pacote de modelo a medir e o acelerador pedido.</summary>
/// <param name="PackageId">Nome da pasta do pacote; é o que aparece no relatório.</param>
/// <param name="PackagePath">Caminho absoluto da pasta do pacote.</param>
/// <param name="Hardware">Acelerador pedido; o provider efetivo vem do runtime, não daqui.</param>
public sealed record AiRuntimeTarget(string PackageId, string PackagePath, AiAccelerationMode Hardware)
{
    /// <summary>Identificador do alvo no relatório.</summary>
    public string Id => PackageId + " · " + Hardware;

    /// <summary>Preferências efetivas deste alvo, com a pasta externa e o acelerador pedidos.</summary>
    public AutocompleteSettings Settings(int contextTokens, int maximumTokens) => new()
    {
        ModelPath = PackagePath,
        Acceleration = Hardware,
        ContextTokens = contextTokens,
        MaximumCompletionTokens = maximumTokens
    };
}
