using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.AiContext;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Facts;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Ai;


/// <summary>
/// Um contexto de editor a medir: a dimensão "contexto" da matriz modelo × hardware × contexto × geração.
/// </summary>
/// <param name="Id">Identificador estável do caso, usado no relatório.</param>
/// <param name="EditorText">Texto da aba no momento do <c>Ctrl+;</c>.</param>
/// <param name="Caret">Posição do cursor dentro de <paramref name="EditorText"/>.</param>
public sealed record AiRuntimeScenario(string Id, string EditorText, int Caret)
{
    /// <summary>Janela de contexto pedida ao modelo, em tokens.</summary>
    public int ContextTokens { get; init; } = 2048;

    /// <summary>Reserva de geração, em tokens: a dimensão "geração" da matriz.</summary>
    public int MaximumTokens { get; init; } = 32;

    /// <summary>Campos do painel de resultado visíveis na aba.</summary>
    public IReadOnlyList<string> ResultFields { get; init; } = [];

    /// <summary>Nomes conhecidos oferecidos ao contrato de contexto.</summary>
    public IReadOnlyList<string> KnownNames { get; init; } = [];

    /// <summary>Comandos recentes do console.</summary>
    public IReadOnlyList<string> RecentCommands { get; init; } = [];

    /// <summary>Aba capturada equivalente, como a interface a produziria.</summary>
    public AutocompleteContextSnapshot ToSnapshot() =>
        new(EditorText, Math.Clamp(Caret, 0, EditorText.Length), Language, "", ResultFields, KnownNames, RecentCommands);

    /// <summary>Linguagem declarada ao contrato; o console é sempre mongosh.</summary>
    public const string Language = "Mongo Console JavaScript";

    /// <summary>
    /// Conjunto padrão: três tamanhos de contexto cruzados com duas reservas de geração. Pequeno o bastante para
    /// caber numa sessão de medição manual e variado o bastante para separar custo de prefill de custo de decode.
    /// </summary>
    public static IReadOnlyList<AiRuntimeScenario> CreateDefault()
    {
        var scenarios = new List<AiRuntimeScenario>();
        foreach (var (id, text, caret, fields, names, history) in Bases())
            foreach (var generation in (int[])[32, 96])
                scenarios.Add(new(id + "-g" + generation.ToString(CultureInfo.InvariantCulture), text, caret)
                {
                    ContextTokens = 2048,
                    MaximumTokens = generation,
                    ResultFields = fields,
                    KnownNames = names,
                    RecentCommands = history
                });
        return scenarios;
    }

    private static IEnumerable<(string Id, string Text, int Caret, string[] Fields, string[] Names, string[] History)> Bases()
    {
        const string small = "db.getCollection(\"customers\").find({ ";
        yield return ("curto", small, small.Length, [], [], []);

        var medium = new StringBuilder()
            .AppendLine("// Relatório mensal de pedidos")
            .AppendLine("const inicio = new Date(\"2026-01-01\");")
            .AppendLine("const fim = new Date(\"2026-02-01\");")
            .AppendLine("db.getCollection(\"orders\").aggregate([")
            .AppendLine("  { $match: { createdAt: { $gte: inicio, $lt: fim } } },")
            .Append("  { $group: { ")
            .ToString();
        yield return ("medio", medium, medium.Length,
            ["_id", "customerId", "total", "status", "createdAt"],
            ["orders", "customers", "products"],
            ["db.orders.countDocuments({})", "db.customers.find({}).limit(5)"]);

        var builder = new StringBuilder();
        builder.AppendLine("// Pipeline de consolidação — não executar em produção sem revisão.");
        for (var index = 0; index < 60; index++)
            builder.Append(CultureInfo.InvariantCulture,
                $"const filtro{index} = {{ status: \"ativo\", regiao: \"BR-{index:D2}\", revisadoEm: null }};\n");
        builder.AppendLine("db.getCollection(\"invoices\").aggregate([");
        builder.AppendLine("  { $match: filtro0 },");
        builder.Append("  { $lookup: { ");
        var large = builder.ToString();
        yield return ("longo", large, large.Length,
            ["_id", "invoiceNumber", "customerId", "amount", "currency", "status", "issuedAt", "paidAt"],
            ["invoices", "customers", "payments", "regions"],
            ["db.invoices.find({ status: \"ativo\" })", "db.payments.aggregate([])", "db.regions.distinct(\"codigo\")"]);
    }
}
