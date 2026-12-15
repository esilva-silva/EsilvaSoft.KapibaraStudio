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
/// Serializa um <see cref="AiRuntimeReport"/> em JSON (critério de aceite 8 e incremento 4.7) e em Markdown. Os dois
/// carregam o mesmo conteúdo.
/// </summary>
/// <remarks>
/// A saída é efêmera e mora em <c>tests/EsilvaSoft.KapibaraStudio.Benchmarks/Ai/output/</c>, ignorada pelo git, pelo
/// mesmo motivo do relatório da Fase 3: medição só vale junto com a máquina que a produziu, e a máquina está dentro
/// do arquivo.
/// </remarks>
public static class AiRuntimeReportWriter
{
    /// <summary>Nome base dos dois arquivos de saída.</summary>
    public const string FileBaseName = "ai-runtime-latency";

    /// <summary>Títulos das seções do Markdown, na ordem em que aparecem.</summary>
    public static IReadOnlyList<string> MarkdownSections { get; } =
    [
        "## Execução",
        "## Máquina",
        "## Hardware detectado",
        "## Alvos",
        "## Métricas por alvo",
        "## Limitação declarada"
    ];

    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>Serializa em JSON indentado com nomes em <c>camelCase</c>.</summary>
    public static string ToJson(AiRuntimeReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return JsonSerializer.Serialize(report, Json);
    }

    /// <summary>Serializa em Markdown com as seções de <see cref="MarkdownSections"/>.</summary>
    public static string ToMarkdown(AiRuntimeReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var culture = CultureInfo.InvariantCulture;
        var builder = new StringBuilder(4096);
        builder.Append("# Perfil de latência da IA local\n\nSaída efêmera do `AiRuntimeHarness`; não commitar.\n\n");

        builder.Append(MarkdownSections[0]).Append("\n\n")
            .Append(culture, $"- Versão do formato: {report.Version}\n")
            .Append(culture, $"- Gerado em (UTC): {report.GeneratedAtUtc:O}\n")
            .Append(culture, $"- Repetições cronometradas por cenário: {report.Repetitions} (aquecimento: {report.WarmupRepetitions})\n")
            .Append(culture, $"- Cenários: {string.Join(", ", report.Scenarios)}\n\n");

        builder.Append(MarkdownSections[1]).Append("\n\n")
            .Append(culture, $"- Sistema: {report.Environment.OperatingSystem}\n")
            .Append(culture, $"- Arquitetura: {report.Environment.Architecture}\n")
            .Append(culture, $"- Processadores lógicos: {report.Environment.LogicalProcessors}\n")
            .Append(culture, $"- Runtime: {report.Environment.Runtime}\n")
            .Append(culture, $"- GC de servidor: {report.Environment.ServerGarbageCollection}\n")
            .Append(culture, $"- Depurador anexado: {report.Environment.DebuggerAttached}\n")
            .Append(culture, $"- Configuração: {report.Environment.Configuration}\n\n");

        builder.Append(MarkdownSections[2]).Append("\n\n")
            .Append("| Tipo | Provider | Dispositivo | Disponível | Motivo |\n| --- | --- | --- | --- | --- |\n");
        foreach (var device in report.DetectedHardware)
            builder.Append(culture, $"| {device.Kind} | {device.Provider} | {device.Name} | {device.IsAvailable} | {device.Reason ?? "—"} |\n");
        builder.Append('\n');

        builder.Append(MarkdownSections[3]).Append("\n\n")
            .Append("| Alvo | Evidência | Provider efetivo | Carga (ms) | Working set pós-carga (MiB) | Pico (MiB) | Casos | Gerados | Recusas |\n")
            .Append("| --- | --- | --- | --- | --- | --- | --- | --- | --- |\n");
        foreach (var target in report.Targets)
            builder.Append(culture,
                $"| {target.TargetId} | {target.Evidence} | {target.EffectiveProvider} | {target.LoadMilliseconds:F0} | "
                + $"{Mebibytes(target.WorkingSetAfterLoadBytes):F0} | {Mebibytes(target.PeakWorkingSetBytes):F0} | {target.Cases} | "
                + $"{target.GeneratedCases} | {Failures(target)} |\n");
        builder.Append('\n');

        builder.Append(MarkdownSections[4]).Append("\n\n");
        foreach (var target in report.Targets)
        {
            builder.Append(culture, $"### {target.TargetId} ({target.Evidence})\n\n")
                .Append("| Métrica | Média | Desvio padrão | Mín | p50 | p95 | Máx |\n| --- | --- | --- | --- | --- | --- | --- |\n");
            AppendMetric(builder, "TTFT do runtime (ms)", target.TimeToFirstToken);
            AppendMetric(builder, "1º texto observado (ms)", target.ObservedFirstText);
            AppendMetric(builder, "total (ms)", target.Total);
            AppendMetric(builder, "tokens/s (decode)", target.TokensPerSecond);
            AppendMetric(builder, "contexto (µs)", target.ContextMicroseconds);
            AppendMetric(builder, "tokenização (µs)", target.TokenizationMicroseconds);
            AppendMetric(builder, "tokens do prompt", target.PromptTokens);
            AppendMetric(builder, "tokens gerados", target.GeneratedTokens);
            AppendMetric(builder, "working set (MiB)", target.WorkingSetBytes, 1d / 1024 / 1024);
            if (target.Scenarios.Count > 0)
            {
                builder.Append("\n| Cenário | Tokens do prompt | Tokens gerados (p50) | TTFT p50 (ms) | TTFT p95 (ms) | Total p50 (ms) | Total p95 (ms) | tokens/s p50 |\n")
                    .Append("| --- | --- | --- | --- | --- | --- | --- | --- |\n");
                foreach (var scenario in target.Scenarios)
                    builder.Append(culture,
                        $"| {scenario.ScenarioId} | {scenario.PromptTokens} | {scenario.GeneratedTokens.Median:F0} | "
                        + $"{scenario.TimeToFirstToken.Median:F1} | {scenario.TimeToFirstToken.Percentile95:F1} | "
                        + $"{scenario.Total.Median:F1} | {scenario.Total.Percentile95:F1} | {scenario.TokensPerSecond.Median:F1} |\n");
            }
            if (target.FirstFailureMessage.Length > 0)
                builder.Append(culture, $"\nPrimeira recusa: {target.FirstFailureMessage}\n");
            builder.Append('\n');
        }

        builder.Append(MarkdownSections[5]).Append("\n\n").Append(report.UiFrameBudgetNote).Append('\n');
        return builder.ToString();
    }

    /// <summary>Escreve os dois arquivos e devolve os caminhos, na ordem JSON, Markdown.</summary>
    public static async Task<IReadOnlyList<string>> WriteAsync(AiRuntimeReport report, string directory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentException.ThrowIfNullOrEmpty(directory);
        Directory.CreateDirectory(directory);
        var json = Path.Combine(directory, FileBaseName + ".json");
        var markdown = Path.Combine(directory, FileBaseName + ".md");
        await File.WriteAllTextAsync(json, ToJson(report), Utf8, cancellationToken).ConfigureAwait(false);
        await File.WriteAllTextAsync(markdown, ToMarkdown(report), Utf8, cancellationToken).ConfigureAwait(false);
        return [json, markdown];
    }

    /// <summary>Diretório de saída padrão, o mesmo do relatório da Fase 3.</summary>
    public static string DefaultDirectory() => AiEvaluationReportWriter.DefaultDirectory();

    private static string Failures(AiRuntimeTargetReport target) =>
        target.Failures.Count == 0 ? "—" : string.Join(", ", target.Failures.Select(entry => entry.Key + "=" + entry.Value.ToString(CultureInfo.InvariantCulture)));

    private static double Mebibytes(long bytes) => bytes / 1024d / 1024d;

    /// <summary>
    /// Uma linha de métrica. O fator só troca a unidade: média, desvio padrão, mínimo, mediana, p95 e máximo são
    /// todos lineares na escala, então multiplicar cada um pelo mesmo fator preserva a estatística.
    /// </summary>
    private static void AppendMetric(StringBuilder builder, string name, AiMetricSummary metric, double scale = 1)
    {
        // Sem amostra não se escreve 0,00: um alvo recusado não é um alvo instantâneo, e a tabela não pode sugerir isso.
        if (metric.Count == 0)
        {
            builder.Append(CultureInfo.InvariantCulture, $"| {name} | — | — | — | — | — | — |\n");
            return;
        }
        builder.Append(CultureInfo.InvariantCulture,
            $"| {name} | {metric.Mean * scale:F2} | {metric.StandardDeviation * scale:F2} | {metric.Minimum * scale:F2} | "
            + $"{metric.Median * scale:F2} | {metric.Percentile95 * scale:F2} | {metric.Maximum * scale:F2} |\n");
    }
}
