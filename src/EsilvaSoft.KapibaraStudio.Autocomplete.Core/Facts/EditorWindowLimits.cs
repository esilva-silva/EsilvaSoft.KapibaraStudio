using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Completion;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;

/// <summary>
/// Tetos da janela sintática. Os números não são novos: são os mesmos do contrato <c>editor-context-v1</c> já em
/// produção em <c>AutocompleteContextBuilder</c> — três comandos recentes, 256 caracteres por comando recente e 1024
/// caracteres de janela por bloco. Reaproveitá-los mantém a janela comparável ao que os pacotes SlopCoder já viram.
/// </summary>
public readonly record struct EditorWindowLimits
{
    public EditorWindowLimits(int maximumPrecedingStatements, int maximumCurrentLength, int maximumPrecedingLength)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maximumPrecedingStatements);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumCurrentLength);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumPrecedingLength);
        MaximumPrecedingStatements = maximumPrecedingStatements;
        MaximumCurrentLength = maximumCurrentLength;
        MaximumPrecedingLength = maximumPrecedingLength;
    }

    /// <summary>
    /// Três vizinhos. É o mesmo <c>Take(3)</c> de <c>RECENT COMMAND</c> do contrato v1: o bastante para o modelo ver o
    /// padrão de uso (conexão, banco, coleção, estilo de filtro) e pouco o bastante para que a janela continue sendo
    /// contexto e não o arquivo inteiro. Também respeita a mitigação de privacidade da Fase 3, que limita quantos
    /// statements do histórico de uma mesma conexão/banco acompanham o pedido.
    /// </summary>
    public const int DefaultMaximumPrecedingStatements = 3;

    /// <summary>1024 caracteres, o mesmo bloco do sufixo/painel de entrada do contrato v1.</summary>
    public const int DefaultMaximumCurrentLength = 1024;

    /// <summary>256 caracteres, o mesmo corte por comando recente do contrato v1.</summary>
    public const int DefaultMaximumPrecedingLength = 256;

    public static EditorWindowLimits Default { get; } =
        new(DefaultMaximumPrecedingStatements, DefaultMaximumCurrentLength, DefaultMaximumPrecedingLength);

    public int MaximumPrecedingStatements { get; }
    public int MaximumCurrentLength { get; }
    public int MaximumPrecedingLength { get; }
}
