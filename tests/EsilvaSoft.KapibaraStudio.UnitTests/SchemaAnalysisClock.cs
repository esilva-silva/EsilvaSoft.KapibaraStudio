namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>The analyzer reads the clock once when it begins a batch.</summary>
internal sealed class SchemaAnalysisClock : TimeProvider
{
    public Action? OnAnalysis { get; set; }
    public int Batches { get; private set; }

    public override DateTimeOffset GetUtcNow()
    {
        Batches++;
        OnAnalysis?.Invoke();
        return DateTimeOffset.UnixEpoch;
    }
}
