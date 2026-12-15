using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;

internal sealed class TokenCacheEntry(ITextSnapshot snapshot, MongoLexerMode mode, int expectedTokens = 0)
{
    public object LexGate { get; } = new();
    /// <summary>Contagem de tokens da versão anterior do mesmo documento, usada só como capacidade inicial.</summary>
    public int ExpectedTokens { get; } = expectedTokens;
    public ITextSnapshot Snapshot { get; } = snapshot;
    public MongoLexerMode Mode { get; } = mode;
    public string? Text { get; set; }
    public IReadOnlyList<MongoToken>? Tokens { get; set; }
}
