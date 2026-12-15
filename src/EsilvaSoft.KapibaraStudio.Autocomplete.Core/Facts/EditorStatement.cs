using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;

/// <summary>
/// Um statement da janela do editor, já recortado do snapshot. <see cref="Text"/> é sempre sintaxe digitada pelo
/// usuário — nunca um valor vindo de execução, porque a única fonte é o texto do documento.
/// </summary>
/// <remarks>
/// <see cref="Truncated"/> não é um detalhe de exibição: um statement cortado deixa de ser um statement inteiro e, por
/// isso, deixa de ser candidato a "statement semelhante" (ver <see cref="SimilarStatementFinder"/>).
/// </remarks>
public sealed record EditorStatement
{
    public EditorStatement(TextSpan span, string text, bool truncated = false)
    {
        ArgumentNullException.ThrowIfNull(text);
        Span = span;
        Text = text;
        Truncated = truncated;
    }

    /// <summary>Posição original no documento; o recorte preserva a origem para diagnóstico e reuso.</summary>
    public TextSpan Span { get; }

    /// <summary>Texto do statement já cortado pelos limites da janela.</summary>
    public string Text { get; }

    /// <summary>Verdadeiro quando o limite de caracteres descartou parte do statement.</summary>
    public bool Truncated { get; }
}
