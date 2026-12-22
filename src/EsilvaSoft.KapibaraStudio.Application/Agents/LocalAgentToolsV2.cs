using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Error codes and limits of the v2 metadata tools (see <c>docs/MVP/contratos/tools-agentes-v2.md#erros</c>).</summary>
internal static class LocalAgentToolsV2
{
    public const string NoTarget = "NoTarget";
    public const string UnknownCollection = "UnknownCollection";
    public const string UnknownDatabase = "UnknownDatabase";
    public const string UnknownField = "UnknownField";
    public const string NoCapturedExecution = "NoCapturedExecution";
    public const string UnknownName = "UnknownName";
    public const string CancelledCode = "Cancelled";

    /// <summary>The tools of package 2: the target's metadata, composed over the v1 metadata reads.</summary>
    public static readonly IReadOnlySet<string> Metadata = new HashSet<string>(StringComparer.Ordinal)
    {
        AgentToolCatalogV2.DescribeTarget, AgentToolCatalogV2.FindFields, AgentToolCatalogV2.ListNames, AgentToolCatalogV2.GetIndexesV2,
    };

    /// <summary>The tools of package 3: the captured execution, composed over get_query_results and get_query_diagnostics.</summary>
    public static readonly IReadOnlySet<string> Results = new HashSet<string>(StringComparer.Ordinal)
    {
        AgentToolCatalogV2.SummarizeResults, AgentToolCatalogV2.GetResults, AgentToolCatalogV2.GetDiagnostics,
    };

    /// <summary>The tools of package 4: a local check of code over the cached schema, and the offline language reference.</summary>
    public static readonly IReadOnlySet<string> Query = new HashSet<string>(StringComparer.Ordinal)
    {
        AgentToolCatalogV2.ValidateQuery, AgentToolCatalogV2.MongoReference,
    };

    /// <summary>The tools of package 5: workspace files, over read_workspace_file, propose_file_edit and create_workspace_file.</summary>
    public static readonly IReadOnlySet<string> Files = new HashSet<string>(StringComparer.Ordinal)
    {
        AgentToolCatalogV2.ReadFile, ProposeFileEdit, CreateWorkspaceFile,
    };

    /// <summary>Every v2 tool the session composes over v1 reads (mongo_reference with none).</summary>
    public static readonly IReadOnlySet<string> Composed =
        new HashSet<string>(Metadata.Concat(Results).Concat(Query).Concat(Files), StringComparer.Ordinal);

    /// <summary>Bytes of <c>{"ok":true,"cut":true,"next":null,"data":}</c> plus slack: what the data leaves to the envelope.</summary>
    internal const int EnvelopeBytes = 48;
}
