namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>
/// Idioma suportado pela interface do Kapibara Studio.
/// </summary>
public sealed record ApplicationLanguage(string Code, string NativeName)
{
    public override string ToString() => NativeName;
}
