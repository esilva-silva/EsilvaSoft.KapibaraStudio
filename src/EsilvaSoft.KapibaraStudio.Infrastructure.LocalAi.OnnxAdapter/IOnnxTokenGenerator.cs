namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

/// <summary>Only the worker reads the sequence. Cancellation can interrupt the generator from a different thread.</summary>
internal interface IOnnxTokenGenerator : IDisposable
{
    void SetTerminated(bool terminated);
    void RewindTo(int count);
    void AppendTokens(int[] input);
    bool IsDone();
    ReadOnlySpan<int> NextSequence();
}
