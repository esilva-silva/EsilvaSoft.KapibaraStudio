using System.Text;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

/// <summary>Bloco nativo em montagem. Argumentos de tool só são interpretados depois do bloco e da mensagem fecharem.</summary>
internal sealed class ClaudeBlockState(ClaudeBlockKind kind)
{
    public ClaudeBlockKind Kind { get; } = kind;
    public StringBuilder Text { get; } = new();
    public string? NativeId { get; init; }
    public string? Name { get; init; }
    public string? Signature { get; set; }
    public string? RedactedData { get; init; }
    public bool Closed { get; set; }
    public bool Overflow { get; set; }
}
