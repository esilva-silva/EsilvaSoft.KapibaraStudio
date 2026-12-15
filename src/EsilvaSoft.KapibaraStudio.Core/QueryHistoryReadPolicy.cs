namespace EsilvaSoft.KapibaraStudio.Core;

internal static class QueryHistoryReadPolicy
{
    internal const int DefaultMaximum = 50;

    internal static void ValidateMaximum(int maximum)
    {
        if (maximum is < 1 or > 200)
            throw new ArgumentOutOfRangeException(nameof(maximum), "O histórico deve conter entre 1 e 200 itens.");
    }
}
