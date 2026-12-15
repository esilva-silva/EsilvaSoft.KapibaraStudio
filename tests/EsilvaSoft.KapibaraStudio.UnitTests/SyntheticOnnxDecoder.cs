using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class SyntheticOnnxDecoder(OnnxGenerationProbe probe) : IIncrementalDecoder
{
    public string Append(int token)
    {
        probe.Events.Enqueue($"decode.{token}");
        return probe.Decode(token);
    }

    public string Flush()
    {
        probe.Events.Enqueue("flush");
        return probe.Flush();
    }

    public void Dispose() => probe.Events.Enqueue("decoder.dispose");
}
