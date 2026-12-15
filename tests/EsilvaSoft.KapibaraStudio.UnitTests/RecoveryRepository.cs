using System.Reflection;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class RecoveryRepository : IProfilerCaptureRepository
{
    public ProfilerCaptureTicket Ticket { get; } = new(1, Guid.NewGuid(), Guid.NewGuid(), "fixture",
        new string('A', 64), DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddMinutes(1),
        new(0, 100, 1m, null), new(1, 50, 0.5m, null), ProfilerCaptureState.Uncertain);
    public bool FailRead { get; init; }
    public int MutationCount { get; private set; }
    public Task<IReadOnlyList<ProfilerCaptureTicket>> GetPendingAsync(CancellationToken cancellationToken = default) =>
        FailRead ? Task.FromException<IReadOnlyList<ProfilerCaptureTicket>>(new InvalidDataException("synthetic-corruption."))
            : Task.FromResult<IReadOnlyList<ProfilerCaptureTicket>>([Ticket]);
    public Task CreateAsync(ProfilerCaptureTicket ticket, CancellationToken cancellationToken = default) { MutationCount++; throw new AssertionException("Unexpected create"); }
    public Task UpdateAsync(ProfilerCaptureTicket ticket, CancellationToken cancellationToken = default) { MutationCount++; throw new AssertionException("Unexpected update"); }
    public Task CompleteAsync(Guid id, CancellationToken cancellationToken = default) { MutationCount++; throw new AssertionException("Unexpected complete"); }
}
