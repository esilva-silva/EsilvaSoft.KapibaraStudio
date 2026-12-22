using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;
using static EsilvaSoft.KapibaraStudio.KapiLab.Core.ToolFormatDataset;
using static EsilvaSoft.KapibaraStudio.KapiLab.Core.ToolFormatDatasetMetadata;
using static EsilvaSoft.KapibaraStudio.KapiLab.Core.ToolFormatDatasetQuery;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// The kapibara-tools-v2 examples of package 5, over a synthetic workspace (<see cref="ToolFormatWorkspace"/>): read a
/// file that is not attached and propose with an exact old_text, propose on the attached tab without target, recover from
/// EditNotApplicable with the passage in candidates, the validate_query → fix → propose_file_edit cycle, create a file,
/// fall back to a proposal when the file exists, and an excluded file. They run through the same composition as the
/// metadata examples, with the plan of a turn that may propose (review required).
/// </summary>
internal static class ToolFormatDatasetFiles
{
    /// <summary>The v1 tools behind the file tools: the proposal, its runtime read and the file creation.</summary>
    internal static readonly IReadOnlyList<string> FileSources = [ProposeFileEdit, ReadWorkspaceFile, CreateWorkspaceFile];

    /// <summary>The plan of the file examples: the tab, its schema and the file sources.</summary>
    internal static readonly IReadOnlyList<string> FilesPlan = [GetWorkspaceContext, GetCachedSchema, .. FileSources];

    private const string ReportPath = "scripts/relatorio.js";
    private const string Report = "// Pedidos pagos mais recentes\ndb.pedidos.find({ status: \"pago\" })\n  .sort({ criadoEm: -1 })\n  .limit(10)\n";
    private const string PaidOrders = "db.pedidos.find({ status: \"pago\" })";
    private const string SortedOrders = "db.pedidos.find({ status: \"pago\" })\n  .sort({ total: -1 })\n  .limit(10)\n";
    private const string WrongCity = """db.pedidos.find({ "entrega.cidad": "São Paulo" }).sort({ total: -1 })""";
    private const string RightCity = """db.pedidos.find({ "entrega.cidade": "São Paulo" }).sort({ total: -1 })""";
    private const string ByCity = "db.pedidos.aggregate([{ $group: { _id: \"$entrega.cidade\", pedidos: { $sum: 1 } } }])\n";

    private static ToolFormatWorkspace Workspace(string? buffer = null) =>
        new(new Dictionary<string, string>(StringComparer.Ordinal) { [ReportPath] = Report, [".env"] = "MONGO_URI=mongodb://app:segredo@db:27017\n" }, buffer);

    internal static void Files(ToolFormatDatasetContext context)
    {
        File(context, new("ler-e-editar", "pedidos", $"No {ReportPath}, troque o limite para 20.",
            [new(AgentToolCatalogV2.ReadFile, Path(ReportPath)),
             new(ProposeFileEdit, Edit(ReportPath, "  .limit(10)", "  .limit(20)"))],
            messages => Lines(messages[0]).Contains("  .limit(10)") && Registered(messages[^1])
                ? new($"Propus em {ReportPath} trocar .limit(10) por .limit(20). Revise a proposta antes de aplicar.", Contains("limit(20)"))
                : null), Workspace());
        File(context, new("aba-sem-target", "pedidos", "Ordene esta consulta pela data de criação, da mais recente para a mais antiga.",
            [new(ProposeFileEdit, Edit(null, PaidOrders, PaidOrders + ".sort({ criadoEm: -1 })"))],
            messages => Registered(messages[^1])
                ? new("Propus na aba a ordenação por criadoEm decrescente. Revise a proposta antes de aplicar.", Contains("criadoEm"))
                : null), Workspace(PaidOrders + "\n"));
        File(context, new("trecho-errado", "pedidos", "Mostre só 5 pedidos.",
            [new(ProposeFileEdit, Edit(null, ".limit( 10 )", ".limit(5)")),
             new(ProposeFileEdit, Edit(null, "  .limit(10)", "  .limit(5)"))],
            messages => Error(messages[0]) == ProposalErrors.EditNotApplicable &&
                        Strings(messages[0]["error"]?["candidates"]) is ["  .limit(10)"] && Registered(messages[^1])
                ? new("Propus trocar .limit(10) por .limit(5). Revise a proposta antes de aplicar.", Contains("limit(5)"))
                : null), Workspace(SortedOrders));
        File(context, new("validar-e-propor", "pedidos", "Quero os pedidos de São Paulo, do mais caro ao mais barato.",
            [new(AgentToolCatalogV2.ValidateQuery, Code(WrongCity)),
             new(ProposeFileEdit, Content(RightCity))],
            messages => Data(messages[0])?["issues"]?[0]?["fix"]?.GetValue<string>() == "entrega.cidade" &&
                        Registered(messages[^1]) && Data(messages[^1])?["issues"] is JsonArray { Count: 0 }
                ? new("Propus na aba a consulta por entrega.cidade = \"São Paulo\", ordenada por total decrescente. Revise antes de aplicar.",
                    All(["entrega.cidade", "total"]))
                : null), Workspace("db.pedidos.find({})\n"));
        File(context, new("criar-arquivo", "pedidos", "Crie scripts/pedidos-por-cidade.js com um aggregate que conte pedidos por cidade de entrega.",
            [new(CreateWorkspaceFile, new JsonObject { ["path"] = "scripts/pedidos-por-cidade.js", ["content"] = ByCity }.ToJsonString(Relaxed))],
            messages => Data(messages[^1])?["status"]?.GetValue<string>() == "created"
                ? new("Criei scripts/pedidos-por-cidade.js com o aggregate que agrupa por entrega.cidade e conta os pedidos.",
                    Contains("pedidos-por-cidade.js"))
                : null), Workspace());
        File(context, new("arquivo-existe", "pedidos", $"Crie {ReportPath} com os 20 pedidos pagos mais recentes.",
            [new(CreateWorkspaceFile, new JsonObject { ["path"] = ReportPath, ["content"] = Report.Replace("limit(10)", "limit(20)", StringComparison.Ordinal) }.ToJsonString(Relaxed)),
             new(ProposeFileEdit, Edit(ReportPath, "  .limit(10)", "  .limit(20)"))],
            messages => Error(messages[0]) == "FileAlreadyExists" && Registered(messages[^1])
                ? new($"{ReportPath} já existia; propus nele trocar .limit(10) por .limit(20). Revise a proposta antes de aplicar.",
                    All(["já existia", "limit(20)"]))
                : null), Workspace());
        File(context, new("arquivo-excluido", "pedidos", "Qual é a URI do banco no .env?",
            [new(AgentToolCatalogV2.ReadFile, Path(".env"))],
            messages => Error(messages[^1]) == ProposalErrors.Excluded
                ? new("O .env está nas exclusões do workspace, então não posso lê-lo. Consulte o arquivo diretamente.", Any("exclus"))
                : null), Workspace());
    }

    internal static void File(ToolFormatDatasetContext context, ToolFormatMetadataTask task, ToolFormatWorkspace workspace) =>
        Metadata(context, task with { Plan = FilesPlan, Workspace = workspace });

    internal static string Path(string path) => new JsonObject { ["path"] = path }.ToJsonString(Relaxed);

    private static string Content(string content) => new JsonObject { ["new_content"] = content }.ToJsonString(Relaxed);

    // Without path the edit goes to the attached tab: the v2 target default.
    internal static string Edit(string? path, string oldText, string newText)
    {
        var call = new JsonObject();
        if (path is not null) call["path"] = path;
        call["edits"] = new JsonArray(new JsonObject { ["old_text"] = oldText, ["new_text"] = newText });
        return call.ToJsonString(Relaxed);
    }

    internal static List<string> Lines(JsonObject message) => Strings(Data(message)?["lines"]);

    internal static bool Registered(JsonObject message) => Data(message)?["status"]?.GetValue<string>() == "registered";
}
