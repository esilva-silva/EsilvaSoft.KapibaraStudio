using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.SyntaxHighlighting;

namespace EsilvaSoft.KapibaraStudio.Application;

internal sealed class Shape(char kind, string value = "")
{
    public char Kind { get; } = kind;
    public string Value { get; } = value;
    public bool Complete { get; set; }
    public List<KeyValuePair<string, Shape>> Properties { get; } = [];
    public List<Shape> Items { get; } = [];
    public Shape? Property(string key) => Properties.LastOrDefault(p => p.Key == key).Value;
}
