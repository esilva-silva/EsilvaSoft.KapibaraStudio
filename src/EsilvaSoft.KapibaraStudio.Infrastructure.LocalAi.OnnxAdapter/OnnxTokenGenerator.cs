using Microsoft.ML.OnnxRuntimeGenAI;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

internal sealed class OnnxTokenGenerator(Generator generator) : IOnnxTokenGenerator
{
    public void SetTerminated(bool terminated) => generator.SetRuntimeOption("terminate_session", terminated ? "1" : "0");
    public void RewindTo(int count) => generator.RewindTo((ulong)count);
    public void AppendTokens(int[] input) => generator.AppendTokens(input);
    public bool IsDone() => generator.IsDone();

    public ReadOnlySpan<int> NextSequence()
    {
        generator.GenerateNextToken();
        return generator.GetSequence(0);
    }

    public void Dispose() => generator.Dispose();
}
