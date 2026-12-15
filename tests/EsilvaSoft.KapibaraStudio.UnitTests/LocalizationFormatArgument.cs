namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class LocalizationFormatArgument(int index, List<int> occurrences) : IFormattable
{
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        occurrences.Add(index);
        return string.Empty;
    }
}
