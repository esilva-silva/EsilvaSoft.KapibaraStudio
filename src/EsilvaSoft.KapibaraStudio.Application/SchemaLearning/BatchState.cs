using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Application.SchemaLearning;

internal sealed class BatchState(bool truncated)
{
    public bool Truncated { get; set; } = truncated;
}
