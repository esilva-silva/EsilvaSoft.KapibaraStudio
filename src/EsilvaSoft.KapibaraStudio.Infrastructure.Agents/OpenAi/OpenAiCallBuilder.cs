using System.Text;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;

internal sealed class OpenAiCallBuilder
{
    public string? NativeId { get; set; }
    public string? Name { get; set; }
    public StringBuilder Arguments { get; } = new();
}
