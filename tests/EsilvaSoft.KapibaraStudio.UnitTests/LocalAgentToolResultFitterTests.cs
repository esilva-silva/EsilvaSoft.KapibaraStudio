using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

public sealed class LocalAgentToolResultFitterTests
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    [Test]
    public void ResultThatFitsIsSentByteForByte()
    {
        var data = QueryResults(3, hasMore: false);

        using var response = Respond(data, Encoding.UTF8.GetByteCount(data));

        Assert.Multiple(() =>
        {
            Assert.That(response.RootElement.GetProperty("result").GetString(), Is.EqualTo(data));
            Assert.That(response.RootElement.GetProperty("truncated").GetBoolean(), Is.False);
            Assert.That(response.RootElement.GetProperty("status").GetString(), Is.EqualTo("Succeeded"));
        });
    }

    [Test]
    public void QueryResultsDropWholeDocumentsAndKeepPagingFlags()
    {
        var data = QueryResults(5, hasMore: false);
        var original = JsonDocument.Parse(data).RootElement.GetProperty("results").EnumerateArray()
            .Select(static item => item.GetString()).ToArray();

        using var response = Respond(data, 768);
        var result = response.RootElement.GetProperty("result").GetString()!;
        using var reduced = JsonDocument.Parse(result);
        var kept = reduced.RootElement.GetProperty("results").EnumerateArray().Select(static item => item.GetString()).ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(Encoding.UTF8.GetByteCount(result), Is.LessThanOrEqualTo(768));
            Assert.That(kept, Has.Length.GreaterThan(0).And.Length.LessThan(original.Length));
            Assert.That(kept, Is.EqualTo(original.Take(kept.Length)), "Nenhum documento Extended JSON é dividido.");
            Assert.That(reduced.RootElement.GetProperty("hasMore").GetBoolean(), Is.True,
                "Itens removidos continuam disponíveis com skip.");
            Assert.That(reduced.RootElement.GetProperty("truncated").GetBoolean(), Is.True);
            Assert.That(reduced.RootElement.GetProperty("sourceTruncated").GetBoolean(), Is.False);
            Assert.That(reduced.RootElement.GetProperty("executionId").GetString(),
                Is.EqualTo(JsonDocument.Parse(data).RootElement.GetProperty("executionId").GetString()));
            Assert.That(response.RootElement.GetProperty("truncated").GetBoolean(), Is.True);
            Assert.That(response.RootElement.GetProperty("status").GetString(), Is.EqualTo("Succeeded"));
        });
    }

    [Test]
    public void DocumentLargerThanTheBudgetBecomesResultTooLargeInsteadOfAnEmptyPage()
    {
        var data = QueryResults(1, hasMore: false, documentPadding: 2048);

        using var response = Respond(data, 768);

        Assert.Multiple(() =>
        {
            Assert.That(response.RootElement.GetProperty("status").GetString(), Is.EqualTo("Failed"));
            Assert.That(response.RootElement.GetProperty("error").GetString(), Is.EqualTo("ResultTooLarge"));
            Assert.That(response.RootElement.GetProperty("result").GetString(), Is.Empty);
            Assert.That(response.RootElement.GetProperty("truncated").GetBoolean(), Is.True);
        });
    }

    [Test]
    public void SchemaFieldsKeepTheirOrderAndStayParseable()
    {
        var fields = Enumerable.Range(0, 60).Select(static index => new
        {
            path = $"endereço.campo{index}", types = new[] { new { type = "string", count = 10 } }, primaryType = "string",
            occurrence = 1.0,
        }).ToArray();
        var data = JsonSerializer.Serialize(new { available = true, source = "sampled", fields, truncated = false }, Web);

        using var response = Respond(data, 1024);
        using var reduced = JsonDocument.Parse(response.RootElement.GetProperty("result").GetString()!);
        var paths = reduced.RootElement.GetProperty("fields").EnumerateArray()
            .Select(static field => field.GetProperty("path").GetString()).ToArray();

        Assert.Multiple(() =>
        {
            Assert.That(paths, Is.EqualTo(fields.Take(paths.Length).Select(static field => field.path)));
            Assert.That(paths, Has.Length.GreaterThan(0).And.Length.LessThan(fields.Length));
            Assert.That(reduced.RootElement.GetProperty("truncated").GetBoolean(), Is.True);
            Assert.That(reduced.RootElement.TryGetProperty("hasMore", out _), Is.False, "O fitter não cria campos fora do schema.");
        });
    }

    [Test]
    public void DiagnosticsTextIsCutAtARuneBoundaryWithoutTouchingIdentifiers()
    {
        var messages = string.Concat(Enumerable.Repeat("falha ção 🐾 ", 200));
        var data = JsonSerializer.Serialize(new
        {
            available = true, executionId = Guid.NewGuid().ToString("D"), tabId = "tab-1", status = "Failed",
            errorCode = "11000", messages, errors = "E11000 duplicate key", durationMs = 12.5, truncated = false,
        }, Web);

        using var response = Respond(data, 600);
        var result = response.RootElement.GetProperty("result").GetString()!;
        using var reduced = JsonDocument.Parse(result);

        Assert.Multiple(() =>
        {
            Assert.That(Encoding.UTF8.GetByteCount(result), Is.LessThanOrEqualTo(600));
            Assert.That(messages, Does.StartWith(reduced.RootElement.GetProperty("messages").GetString()!));
            Assert.That(reduced.RootElement.GetProperty("messages").GetString(), Is.Not.Empty);
            Assert.That(reduced.RootElement.GetProperty("errorCode").GetString(), Is.EqualTo("11000"));
            Assert.That(reduced.RootElement.GetProperty("executionId").GetString(),
                Is.EqualTo(JsonDocument.Parse(data).RootElement.GetProperty("executionId").GetString()));
            Assert.That(reduced.RootElement.GetProperty("truncated").GetBoolean(), Is.True);
        });
    }

    [Test]
    public void JsonWithoutItsOwnTruncationFlagIsNeverSilentlyReduced()
    {
        var data = JsonSerializer.Serialize(new { workspaceFolder = new string('w', 900), activeFile = (object?)null, tab = (object?)null }, Web);

        using var response = Respond(data, 256);

        Assert.Multiple(() =>
        {
            Assert.That(response.RootElement.GetProperty("error").GetString(), Is.EqualTo("ResultTooLarge"));
            Assert.That(response.RootElement.GetProperty("result").GetString(), Is.Empty);
        });
    }

    [Test]
    public void FailedResultKeepsItsOwnErrorCodeWhenItsDataCannotFit()
    {
        var data = JsonSerializer.Serialize(new { names = new[] { new string('n', 400) }, truncated = false }, Web);
        var result = new AgentToolResult(default, default, default, AgentToolResultStatus.Denied, data, "PermissionDenied");

        using var response = JsonDocument.Parse(LocalAgentPromptBuilder.BuildToolResponse(result, 128));

        Assert.Multiple(() =>
        {
            Assert.That(response.RootElement.GetProperty("status").GetString(), Is.EqualTo("Denied"));
            Assert.That(response.RootElement.GetProperty("error").GetString(), Is.EqualTo("PermissionDenied"));
            Assert.That(response.RootElement.GetProperty("truncated").GetBoolean(), Is.True);
        });
    }

    private static JsonDocument Respond(string data, int maximumBytes) =>
        JsonDocument.Parse(LocalAgentPromptBuilder.BuildToolResponse(
            new AgentToolResult(default, default, default, AgentToolResultStatus.Succeeded, data), maximumBytes));

    private static string QueryResults(int count, bool hasMore, int documentPadding = 0)
    {
        var results = Enumerable.Range(0, count).Select(index => JsonSerializer.Serialize(new
        {
            _id = new Dictionary<string, string> { ["$oid"] = $"65a1f0c2e4b0a1b2c3d4e5{index:x2}" },
            nome = $"Cliente ção {index}", endereco = new { cidade = "São Paulo", uf = "SP" },
            nota = new string('x', documentPadding),
        })).ToArray();
        return JsonSerializer.Serialize(new
        {
            available = true, executionId = Guid.NewGuid().ToString("D"), tabId = "tab-1", resultIndex = 0,
            resultSetCount = 1, results, hasMore, truncated = false, sourceTruncated = false,
        }, Web);
    }
}
