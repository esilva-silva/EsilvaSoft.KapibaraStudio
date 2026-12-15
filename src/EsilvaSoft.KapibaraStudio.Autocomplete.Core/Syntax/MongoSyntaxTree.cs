using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;


public sealed class MongoSyntaxTree
{
    public MongoSyntaxTree(TextSnapshotVersion version, MongoSyntaxNode root,
        IReadOnlyList<MongoToken> tokens, IReadOnlyList<MongoSyntaxDiagnostic> diagnostics, int reusedStatementCount = 0)
    {
        Version = version;
        Root = root;
        Tokens = tokens.ToArray();
        Diagnostics = diagnostics.ToArray();
        ReusedStatementCount = reusedStatementCount;
    }

    public TextSnapshotVersion Version { get; }
    public MongoSyntaxNode Root { get; }
    public IReadOnlyList<MongoToken> Tokens { get; }
    public IReadOnlyList<MongoSyntaxDiagnostic> Diagnostics { get; }
    /// <summary>Number of statement nodes reused from the preceding version by incremental parsing.</summary>
    public int ReusedStatementCount { get; }
}
