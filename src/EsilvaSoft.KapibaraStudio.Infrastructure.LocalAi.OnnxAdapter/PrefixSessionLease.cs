namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

internal sealed class PrefixSessionLease<T> : IDisposable where T : IDisposable
{
    internal required PrefixSessionCache<T> Owner { get; init; }
    internal required string Key { get; init; }
    internal required T Generator { get; init; }
    internal int ContextLength { get; init; }
    internal long LastUsed { get; set; }
    internal bool Active { get; set; }
    internal bool Removed { get; set; }
    internal CancellationTokenRegistration Registration { get; set; }
    internal int[] Tokens { get; set; } = [];
    public void Dispose() => Owner.Return(this);
}
