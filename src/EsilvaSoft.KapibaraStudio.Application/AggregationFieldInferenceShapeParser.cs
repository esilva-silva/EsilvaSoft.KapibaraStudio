using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.SyntaxHighlighting;

namespace EsilvaSoft.KapibaraStudio.Application;

internal sealed class AggregationFieldInferenceShapeParser(string source, SyntaxToken[] tokens)
{
    public string Text(int index) => index >= 0 && index < tokens.Length ? source.Substring(tokens[index].Start, tokens[index].Length) : "";
    public Shape Read(ref int index, int depth)
    {
        if (index >= tokens.Length || depth > 64) { index = tokens.Length; return new('v'); }
        var value = Text(index++);
        if (value is "{" or "[")
        {
            var node = new Shape(value[0]); var close = value == "{" ? "}" : "]";
            while (index < tokens.Length)
            {
                if (Text(index) == close) { index++; node.Complete = true; return node; }
                if (Text(index) == ",") { index++; continue; }
                if (node.Kind == '{')
                {
                    var key = Decode(Text(index++));
                    if (Text(index) != ":") return node;
                    index++; node.Properties.Add(new(key, Read(ref index, depth + 1)));
                }
                else node.Items.Add(Read(ref index, depth + 1));
            }
            return node;
        }
        var quoted = value.StartsWith('"') || value.StartsWith('\'');
        var scalar = new Shape(quoted ? 's' : 'v', quoted ? Decode(value) : value)
        { Complete = !quoted || value.Length > 1 && value[^1] == value[0] };
        // BSON constructor calls and expressions are opaque; consume their tokens, never execute them.
        if (Text(index) == "(")
        {
            var balance = 0;
            do { var current = Text(index++); if (current == "(") balance++; if (current == ")") balance--; }
            while (index < tokens.Length && balance > 0);
            scalar.Complete = balance == 0;
        }
        return scalar;
    }
    private static string Decode(string value)
    {
        if (value.StartsWith('"')) { try { return JsonSerializer.Deserialize<string>(value) ?? ""; } catch (JsonException) { return ""; } }
        if (value.StartsWith('\'')) return value.Length > 1 && value[^1] == '\'' && !value.Contains('\\') ? value[1..^1] : "";
        return value;
    }
}
