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
/// Relatório de uma execução do <see cref="AiRuntimeHarness"/>: um documento por máquina, com a matriz de alvos
/// medidos e a origem da evidência de cada um.
/// </summary>
public sealed record AiRuntimeReport
{
    /// <summary>Versão do formato deste documento.</summary>
    public const int FormatVersion = 1;

    /// <summary>
    /// Limitação declarada do instrumento, gravada dentro do próprio relatório para que ninguém a perca ao copiar o
    /// arquivo. Ver <see cref="AiRuntimeHarness"/>.
    /// </summary>
    public const string UiFrameBudgetLimitation =
        "Este harness é um processo de console sem Avalonia: ele não mede orçamento por quadro da interface durante a "
        + "geração. Ausência de travamento observável em CPU está coberta pelos testes Headless de A42; a medição de "
        + "quadros exige o aplicativo nativo rodando e é evidência manual, não deste relatório.";

    /// <summary>Versão do formato.</summary>
    public int Version { get; init; } = FormatVersion;

    /// <summary>Instante UTC da agregação.</summary>
    public required DateTimeOffset GeneratedAtUtc { get; init; }

    /// <summary>Repetições cronometradas por caso.</summary>
    public required int Repetitions { get; init; }

    /// <summary>Repetições descartadas por caso antes de cronometrar.</summary>
    public required int WarmupRepetitions { get; init; }

    /// <summary>Máquina e runtime da medição.</summary>
    public required AiEvaluationEnvironment Environment { get; init; }

    /// <summary>Aceleradores que o runtime desta compilação relatou nesta máquina.</summary>
    public required IReadOnlyList<AiHardwareDevice> DetectedHardware { get; init; }

    /// <summary>Cenários medidos, na ordem.</summary>
    public required IReadOnlyList<string> Scenarios { get; init; }

    /// <summary>Um bloco por alvo: pacote × acelerador.</summary>
    public required IReadOnlyList<AiRuntimeTargetReport> Targets { get; init; }

    /// <summary>Limitação de medição de interface; constante, e por isso sempre presente.</summary>
    public string UiFrameBudgetNote { get; init; } = UiFrameBudgetLimitation;
}
