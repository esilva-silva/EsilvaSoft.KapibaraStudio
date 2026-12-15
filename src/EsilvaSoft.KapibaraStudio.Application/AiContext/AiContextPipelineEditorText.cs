using System.Globalization;
using System.Text;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Application.AiContext;

/// <summary>
/// O par de textos do editor que o corte consome, e de onde ele veio.
/// </summary>
/// <remarks>
/// <para><strong>Por que um tipo e não dois parâmetros soltos.</strong> As duas metades precisam vir sempre da
/// mesma fonte: misturar o prefixo da janela sintática com o sufixo do contrato produziria um par que não existe
/// em documento nenhum, e o modelo veria um cursor no meio de dois recortes diferentes.</para>
/// <para><strong>Privacidade.</strong> É um par de <c>string</c> vivo só durante <see cref="AiContextPipeline.Build"/>; nada aqui é
/// guardado em campo, cache ou métrica.</para>
/// </remarks>
internal readonly record struct AiContextPipelineEditorText(string Prefix, string Suffix)
{
    /// <summary>
    /// Escolhe a fonte. A janela sintática de A32b ganha do recorte por caracteres do contrato quando existe, tem
    /// conteúdo e o usuário não desligou o contexto do editor; caso contrário o par é o do contrato, byte a byte.
    /// </summary>
    public static AiContextPipelineEditorText For(AiPromptRequest request, AutocompleteRequest built)
        => request.Settings.UseEditorContext && request.Window is { IsEmpty: false } window
            ? Split(window)
            : new(built.Prefix, built.Suffix);

    /// <summary>
    /// Parte <see cref="EditorWindow.Render"/> no cursor. O prefixo é a forma canônica da janela até o cursor
    /// (vizinhos em ordem de documento, statement atual por último) e o sufixo é a cauda do statement atual — que
    /// é o que o formato FIM espera depois do ponto de inserção. Sem statement atual, o cursor está depois do
    /// último <c>;</c>: os vizinhos terminam em quebra de linha e o sufixo é vazio, porque não há cauda nenhuma.
    /// </summary>
    private static AiContextPipelineEditorText Split(EditorWindow window)
    {
        var prefix = new StringBuilder();
        foreach (var statement in window.Preceding) prefix.Append(statement.Text).Append('\n');
        if (window.Current is not { } current) return new(prefix.ToString(), "");
        var cut = Math.Clamp(window.CaretOffset - current.Span.Start, 0, current.Text.Length);
        // O cursor de um editor não cai dentro de um par substituto, mas uma janela construída à mão poderia;
        // recuar um caractere mantém a garantia que Window() já dá para o corte geométrico.
        if (cut > 0 && cut < current.Text.Length && char.IsLowSurrogate(current.Text[cut])) cut--;
        return new(prefix.Append(current.Text[..cut]).ToString(), current.Text[cut..]);
    }
}
