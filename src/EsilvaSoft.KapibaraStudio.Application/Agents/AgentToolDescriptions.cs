namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>Versioned prompt/catalog descriptions. Unknown extension tools retain their name.</summary>
public static class AgentToolDescriptions
{
    public const string Version = "kapibara-tool-descriptions-v2";

    public static string Get(string name) => name switch
    {
        "list_connections" => "List authorized connection profiles without credentials.",
        "list_databases" => "List database names on an authorized connection.",
        "list_collections" => "List collection names in an authorized database without querying documents.",
        "get_indexes" => "Read ordinary index metadata for an authorized collection.",
        "get_search_indexes" => "Read Atlas Search index metadata for an authorized collection.",
        "get_cached_schema" => "Read field metadata already cached by the IDE; never sample documents.",
        "get_workspace_context" => "Get authorized metadata of the original tab and workspace. No buffer text or results.",
        "get_query_results" => "Read the last authorized human query results from this tab to identify exact field paths. Use {} for the first page. Never executes a query.",
        "get_query_diagnostics" => "Read authorized errors and logs already captured from human executions.",
        "propose_file_edit" => "Propose code for review. Attached tab (even untitled): target='active_buffer', omit path. Workspace file: path only as target. Supply new_content OR edits with old_text and new_text.",
        "create_workspace_file" => "Create a new workspace file only with write opt-in and explicit confirmation; never overwrite.",
        "approve" => "Request the confirmation required by the active turn plan; does not bypass permissions.",
        _ => name,
    };
}
