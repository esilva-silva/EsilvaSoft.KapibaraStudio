using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Plano Agent DirectML, B4: o resultado de tool que excede o limite do perfil é cortado em fronteira de estrutura JSON,
/// sempre ainda válido; texto que não é objeto/array JSON continua cortado por rune.
/// </summary>
[TestFixture]
public sealed class ToolResultCompactorTests
{
    private static readonly JsonSerializerOptions Relaxed = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private static int Bytes(string text) => Encoding.UTF8.GetByteCount(text);

    [Test]
    public void AResultWithinTheLimitIsKeptByteForByte()
    {
        const string data = "{ \"a\" : 1 }";
        Assert.Multiple(() =>
        {
            Assert.That(ToolResultCompactor.Bound(data, 64, out var truncated), Is.EqualTo(data));
            Assert.That(truncated, Is.False);
        });
    }

    [Test]
    public void AnArrayKeepsItsLeadingWholeElementsAndStaysValidJson()
    {
        var items = Enumerable.Range(0, 50).Select(index => new { name = "colecao_" + index, count = index * 1000 }).ToArray();
        var data = JsonSerializer.Serialize(items);
        var bounded = ToolResultCompactor.Bound(data, 768, out var truncated);
        using var document = JsonDocument.Parse(bounded);
        Assert.Multiple(() =>
        {
            Assert.That(truncated, Is.True);
            Assert.That(Bytes(bounded), Is.LessThanOrEqualTo(768));
            Assert.That(document.RootElement.GetArrayLength(), Is.InRange(1, 49));
            Assert.That(document.RootElement[0].GetProperty("name").GetString(), Is.EqualTo("colecao_0"));
            foreach (var element in document.RootElement.EnumerateArray())
                Assert.That(element.EnumerateObject().Count(), Is.EqualTo(2), "Nenhum elemento fica pela metade.");
        });
    }

    [Test]
    public void ANestedContainerThatDoesNotFitIsEnteredInsteadOfDropped()
    {
        var data = JsonSerializer.Serialize(new
        {
            database = "vendas",
            collections = Enumerable.Range(0, 200).Select(index => "c" + index).ToArray(),
            total = 200,
        });
        var bounded = ToolResultCompactor.Bound(data, 300, out var truncated);
        using var document = JsonDocument.Parse(bounded);
        var root = document.RootElement;
        Assert.Multiple(() =>
        {
            Assert.That(truncated, Is.True);
            Assert.That(Bytes(bounded), Is.LessThanOrEqualTo(300));
            Assert.That(root.GetProperty("database").GetString(), Is.EqualTo("vendas"));
            Assert.That(root.GetProperty("collections").GetArrayLength(), Is.GreaterThan(10));
            Assert.That(root.TryGetProperty("total", out _), Is.False, "Depois do primeiro membro que não cabe, nada mais entra.");
        });
    }

    [Test]
    public void MultibyteTextIsMeasuredInUtf8AndNeverSplit()
    {
        var data = JsonSerializer.Serialize(Enumerable.Range(0, 40).Select(index => "índice-数据-" + index).ToArray(),
            Relaxed);
        var bounded = ToolResultCompactor.Bound(data, 120, out _);
        using var document = JsonDocument.Parse(bounded);
        Assert.Multiple(() =>
        {
            Assert.That(Bytes(bounded), Is.LessThanOrEqualTo(120));
            Assert.That(document.RootElement[0].GetString(), Is.EqualTo("índice-数据-0"));
        });
    }

    [Test]
    public void TextThatIsNotAJsonContainerIsCutByRune()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ToolResultCompactor.Bound("ááááá", 5, out var cut), Is.EqualTo("áá"));
            Assert.That(cut, Is.True);
            Assert.That(ToolResultCompactor.Bound("[1, 2, 3 broken", 6, out _), Is.EqualTo("[1, 2,"), "JSON inválido usa o corte por rune.");
        });
    }

    [Test]
    public void TheToolResponseEnvelopeUsesTheStructuralCutAndFlagsTruncation()
    {
        var data = JsonSerializer.Serialize(Enumerable.Range(0, 100).ToArray());
        var response = LocalAgentPromptBuilder.BuildToolResponse(
            new(AgentSessionId.New(), AgentTurnId.New(), AgentToolCallId.New(), AgentToolResultStatus.Succeeded, data, null), 64);
        using var envelope = JsonDocument.Parse(response);
        var result = envelope.RootElement.GetProperty("result").GetString()!;
        using var inner = JsonDocument.Parse(result);
        Assert.Multiple(() =>
        {
            Assert.That(envelope.RootElement.GetProperty("truncated").GetBoolean(), Is.True);
            Assert.That(Bytes(result), Is.LessThanOrEqualTo(64));
            Assert.That(inner.RootElement.ValueKind, Is.EqualTo(JsonValueKind.Array));
        });
    }
}
