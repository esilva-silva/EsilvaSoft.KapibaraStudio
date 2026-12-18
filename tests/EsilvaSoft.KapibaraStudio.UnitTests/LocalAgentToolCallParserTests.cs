using EsilvaSoft.KapibaraStudio.Application.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

public sealed class LocalAgentToolCallParserTests
{
    [Test]
    public void ParsesHermesEnvelopeAcrossFragmentsAndReturnsOnlyVisibleText()
    {
        var parser = new LocalAgentToolCallParser();

        Assert.That(parser.Append("Antes <tool_"), Is.EqualTo("Antes "));
        Assert.That(parser.Append("call>{\"name\":\"get_indexes\",\"arguments\":{\"collection\":\"items\"}}"), Is.EqualTo(""));
        Assert.That(parser.Append("</tool_call>", final: true), Is.EqualTo(""));

        Assert.That(parser.ErrorCode, Is.Null);
        Assert.That(parser.ToolName, Is.EqualTo("get_indexes"));
        Assert.That(parser.ArgumentsJson, Is.EqualTo("{\"collection\":\"items\"}"));
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    [TestCase(4)]
    [TestCase(5)]
    [TestCase(6)]
    [TestCase(7)]
    [TestCase(8)]
    [TestCase(9)]
    [TestCase(10)]
    [TestCase(11)]
    public void ParsesWhenClosingMarkerIsSplitAtEveryBoundary(int splitAt)
    {
        const string closingMarker = "</tool_call>";
        var parser = new LocalAgentToolCallParser();

        Assert.That(parser.Append("<tool_call>{\"name\":\"get_indexes\",\"arguments\":{\"collection\":\"items\"}}"), Is.Empty);
        Assert.That(parser.Append(closingMarker[..splitAt]), Is.Empty);
        Assert.That(parser.ErrorCode, Is.Null);
        Assert.That(parser.Append(closingMarker[splitAt..], final: true), Is.Empty);

        Assert.That(parser.ErrorCode, Is.Null);
        Assert.That(parser.ToolName, Is.EqualTo("get_indexes"));
        Assert.That(parser.ArgumentsJson, Is.EqualTo("{\"collection\":\"items\"}"));
    }

    [Test]
    public void PreservesPartialClosingMarkerPrefixThatContinuesAsPayloadText()
    {
        const string arguments = "{\"text\":\"literal </tool_caX remains data\"}";
        var parser = new LocalAgentToolCallParser();

        Assert.That(parser.Append("<tool_call>{\"name\":\"get_indexes\",\"arguments\":{\"text\":\"literal </tool_ca"), Is.Empty);
        Assert.That(parser.Append("X remains data\"}}"), Is.Empty);
        Assert.That(parser.Append("</tool_call>", final: true), Is.Empty);

        Assert.That(parser.ErrorCode, Is.Null);
        Assert.That(parser.ToolName, Is.EqualTo("get_indexes"));
        Assert.That(parser.ArgumentsJson, Is.EqualTo(arguments));
    }

    [TestCase("{\"name\":\"get_indexes\",\"arguments\":[]}")]
    [TestCase("{\"name\":\"get_indexes\",\"arguments\":{},\"extra\":true}")]
    [TestCase("{\"name\":\"../write\",\"arguments\":{}}")]
    [TestCase("{\"name\":\"get_indexes\",\"arguments\":{\"deep\":{\"deep\":{\"deep\":{\"deep\":{\"deep\":{\"deep\":{\"deep\":{\"deep\":{\"deep\":{\"deep\":{\"deep\":{\"deep\":{\"deep\":{\"deep\":{\"deep\":{\"deep\":{}}}}}}}}}}}}}}}}}}")]
    public void RejectsInvalidArgumentShapesOrNames(string json)
    {
        var parser = new LocalAgentToolCallParser();
        parser.Append("<tool_call>" + json + "</tool_call>", final: true);

        Assert.That(parser.ErrorCode, Is.EqualTo("InvalidToolCallFormat"));
        Assert.That(parser.ToolName, Is.Null);
    }

    [Test]
    public void RejectsTruncatedAndOversizedCalls()
    {
        var truncated = new LocalAgentToolCallParser();
        truncated.Append("<tool_call>{\"name\":\"get_indexes\",\"arguments\":{}", final: true);

        var oversized = new LocalAgentToolCallParser(maximumCallCharacters: 16);
        oversized.Append("<tool_call>{\"name\":\"get_indexes\",\"arguments\":{}}</tool_call>", final: true);

        Assert.That(truncated.ErrorCode, Is.EqualTo("InvalidToolCallFormat"));
        Assert.That(oversized.ErrorCode, Is.EqualTo("InvalidToolCallFormat"));
    }

    private const string IndexesCall = "{\"name\":\"get_indexes\",\"arguments\":{\"collection\":\"items\"}}";

    [Test]
    public void TolerantParserReadsAFencedCallWithParameters()
    {
        const string call = "<tool_call>```json\n{\"name\":\"get_indexes\",\"parameters\":{\"collection\":\"items\"}}\n```</tool_call>";
        var tolerant = new LocalAgentToolCallParser(tolerant: true);
        var strict = new LocalAgentToolCallParser();

        Assert.That(tolerant.Append(call, final: true), Is.Empty);
        strict.Append(call, final: true);

        Assert.Multiple(() =>
        {
            Assert.That(tolerant.ErrorCode, Is.Null);
            Assert.That(tolerant.ToolName, Is.EqualTo("get_indexes"));
            Assert.That(tolerant.ArgumentsJson, Is.EqualTo("{\"collection\":\"items\"}"));
            Assert.That(tolerant.Normalizations, Is.EqualTo(new[] { LocalAgentToolCallParser.FenceNormalization, LocalAgentToolCallParser.ParametersNormalization }));
            Assert.That(strict.ErrorCode, Is.EqualTo("InvalidToolCallFormat"), "o v1 não muda");
        });
    }

    [TestCase("{\"name\":\"get_indexes\",\"arguments\":{},\"parameters\":{}}", Description = "Os dois nomes juntos continuam inválidos.")]
    [TestCase("```python\n{\"name\":\"get_indexes\",\"arguments\":{}}\n```", Description = "Só cerca json ou sem linguagem.")]
    [TestCase("```{\"name\":\"get_indexes\",\"arguments\":{}}```", Description = "A cerca ocupa a própria linha.")]
    public void TolerantParserStillRefusesWhatItCannotReadSafely(string body)
    {
        var parser = new LocalAgentToolCallParser(tolerant: true);

        parser.Append("<tool_call>" + body + "</tool_call>", final: true);

        Assert.That(parser.ErrorCode, Is.EqualTo("InvalidToolCallFormat"));
    }

    [Test]
    public void TolerantParserShowsTextAfterTheCallAndKeepsWhereTheCallSits()
    {
        var tolerant = new LocalAgentToolCallParser(tolerant: true);
        var strict = new LocalAgentToolCallParser();

        var first = tolerant.Append("Vou ver. <tool_call>" + IndexesCall + "</tool_call>\nPronto");
        var second = tolerant.Append(" já.", final: true);
        strict.Append("<tool_call>" + IndexesCall + "</tool_call>\nPronto", final: true);

        Assert.Multiple(() =>
        {
            Assert.That(first + second, Is.EqualTo("Vou ver. \nPronto já."));
            Assert.That(tolerant.TextBeforeCall, Is.EqualTo("Vou ver. ".Length));
            Assert.That(tolerant.ToolName, Is.EqualTo("get_indexes"));
            Assert.That(tolerant.Normalizations, Is.EqualTo(new[] { LocalAgentToolCallParser.TrailingTextNormalization }));
            Assert.That(strict.ErrorCode, Is.EqualTo("InvalidToolCallFormat"), "o v1 não muda");
        });
    }

    [Test]
    public void TolerantParserRecordsWhitespaceAfterTheCallWithoutShowingIt()
    {
        var parser = new LocalAgentToolCallParser(tolerant: true);

        var text = parser.Append("<tool_call>" + IndexesCall + "</tool_call>\n\n") + parser.Append("", final: true);

        Assert.Multiple(() =>
        {
            Assert.That(text, Is.Empty);
            Assert.That(parser.ToolName, Is.EqualTo("get_indexes"));
            Assert.That(parser.Normalizations, Is.EqualTo(new[] { LocalAgentToolCallParser.WhitespaceNormalization }));
        });
    }

    [Test]
    public void TolerantParserRunsOnlyTheFirstCallOfAStep()
    {
        var parser = new LocalAgentToolCallParser(tolerant: true);

        var text = parser.Append("<tool_call>" + IndexesCall + "</tool_call> e <tool_") +
            parser.Append("call>{\"name\":\"list_databases\",\"arguments\":{}}</tool_call> fim", final: true);

        Assert.Multiple(() =>
        {
            Assert.That(text, Is.EqualTo(" e "), "o resto do passo, a partir do segundo bloco, é descartado");
            Assert.That(parser.ToolName, Is.EqualTo("get_indexes"));
            Assert.That(parser.ErrorCode, Is.Null);
            Assert.That(parser.Normalizations, Is.EqualTo(new[] { LocalAgentToolCallParser.TrailingTextNormalization, LocalAgentToolCallParser.ExtraCallNormalization }));
        });
    }
}
