using System.Globalization;
using System.Text;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application.AiContext;

/// <summary>
/// Relatório de uma calibração da razão <c>tokens/caractere</c> contra o tokenizer real.
/// </summary>
/// <param name="SampleCount">Amostras com pelo menos um caractere.</param>
/// <param name="TotalCharacters">Soma dos caracteres UTF-16 das amostras.</param>
/// <param name="TotalTokens">Soma das contagens exatas devolvidas pelo <see cref="ITokenCounter"/>.</param>
/// <param name="Mean">Razão agregada <c>TotalTokens / TotalCharacters</c>; descreve o corpus, não a pior amostra.</param>
/// <param name="Minimum">Menor razão observada em uma amostra.</param>
/// <param name="Maximum">Maior razão observada em uma amostra.</param>
/// <param name="Percentile">Razão do percentil escolhido, por posto mais próximo sobre as razões por amostra.</param>
/// <param name="PercentileRank">Percentil usado, entre 0 e 1.</param>
/// <param name="Recommended">Razão a injetar em <see cref="TokenRatioEstimator"/>; é <paramref name="Percentile"/>.</param>
public sealed record TokenRatioCalibrationReport(int SampleCount, long TotalCharacters, long TotalTokens,
    double Mean, double Minimum, double Maximum, double Percentile, double PercentileRank, double Recommended)
{
    /// <summary>Estimador pronto com a razão recomendada.</summary>
    public TokenRatioEstimator CreateEstimator() => new(Recommended);

    /// <summary>Relatório curto, em uma linha por métrica; invariante de cultura para poder ir a um arquivo de log.</summary>
    public string Format()
    {
        var report = new StringBuilder();
        report.Append(CultureInfo.InvariantCulture, $"amostras={SampleCount} caracteres={TotalCharacters} tokens={TotalTokens}").Append('\n');
        report.Append(CultureInfo.InvariantCulture, $"media={Mean:0.0000} minimo={Minimum:0.0000} maximo={Maximum:0.0000}").Append('\n');
        report.Append(CultureInfo.InvariantCulture, $"p{PercentileRank * 100:0}={Percentile:0.0000} recomendada={Recommended:0.0000}").Append('\n');
        return report.ToString();
    }
}
