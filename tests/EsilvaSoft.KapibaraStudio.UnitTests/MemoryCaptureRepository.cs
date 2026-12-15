using System.Reflection;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class MemoryCaptureRepository(ProfilerCaptureTicket ticket) : IProfilerCaptureRepository
{
    public List<ProfilerCaptureTicket> Items { get; } = [ticket];
    public bool FailComplete { get; init; }
    public Task<IReadOnlyList<ProfilerCaptureTicket>> GetPendingAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<ProfilerCaptureTicket>>(Items.ToArray());
    public Task CreateAsync(ProfilerCaptureTicket item, CancellationToken cancellationToken = default) { Items.Add(item); return Task.CompletedTask; }
    public Task UpdateAsync(ProfilerCaptureTicket item, CancellationToken cancellationToken = default) { Items[Items.FindIndex(x => x.Id == item.Id)] = item; return Task.CompletedTask; }
    public Task CompleteAsync(Guid id, CancellationToken cancellationToken = default) { if (FailComplete) throw new IOException("Synthetic persistence failure"); Items.RemoveAll(x => x.Id == id); return Task.CompletedTask; }
}
