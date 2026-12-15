using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class SyntheticOnnxGenerator(OnnxGenerationProbe probe, int?[] steps) : IOnnxTokenGenerator
{
    private int[] _sequence = [];
    private int _step;

    public void SetTerminated(bool terminated)
    {
        probe.Events.Enqueue(terminated ? "terminate" : "reset");
        if (terminated) probe.Terminated.TrySetResult();
    }

    public void RewindTo(int count) { _sequence = _sequence[..count]; _step = 0; }
    public void AppendTokens(int[] input) => _sequence = [.. _sequence, .. input];
    public bool IsDone() => _step >= steps.Length;

    public ReadOnlySpan<int> NextSequence()
    {
        if (steps[_step++] is { } id) _sequence = [.. _sequence, id];
        return _sequence;
    }

    public void Dispose() => probe.Events.Enqueue("generator.dispose");
}
