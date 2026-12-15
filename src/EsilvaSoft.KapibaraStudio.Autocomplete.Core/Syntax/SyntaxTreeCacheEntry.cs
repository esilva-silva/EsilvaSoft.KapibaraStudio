using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;

internal sealed class SyntaxTreeCacheEntry(ITextSnapshot snapshot, MongoLexerMode mode, MongoSyntaxTree? previousTree = null,
    ITextSnapshot? previousSnapshot = null, IReadOnlyList<TextChange>? changes = null)
{
    public object ParseGate { get; } = new();
    public ITextSnapshot Snapshot { get; } = snapshot;
    public MongoLexerMode Mode { get; } = mode;
    public MongoSyntaxTree? Tree { get; set; }
    public MongoSyntaxTree? PreviousTree { get; } = previousTree;
    public ITextSnapshot? PreviousSnapshot { get; } = previousSnapshot;
    public IReadOnlyList<TextChange>? Changes { get; } = changes;
}
