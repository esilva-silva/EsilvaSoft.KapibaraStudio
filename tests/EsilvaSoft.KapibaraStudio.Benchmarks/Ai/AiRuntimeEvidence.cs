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

/// <summary>
/// Origem de um número deste relatório. Nunca é decorativa: fake determinístico e modelo real não são a mesma
/// categoria de evidência e não podem ser somados, comparados nem citados como se fossem.
/// </summary>
public enum AiRuntimeEvidence
{
    /// <summary>
    /// Runtime falso com latência programada. Prova <em>lógica</em> — fila, prioridade, preempção, cooldown, limite
    /// de espera — e absolutamente nada sobre o custo de inferência de um modelo de verdade.
    /// </summary>
    DeterministicFake,

    /// <summary>
    /// Pesos ONNX reais em hardware real. É a única origem que autoriza afirmar TTFT, tokens/s ou working set de um
    /// pacote; vale só para a máquina descrita em <see cref="AiRuntimeReport.Environment"/>.
    /// </summary>
    RealModel
}
