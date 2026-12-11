using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>A network whose IPv6 route drops packets must not keep the model listing from reaching Hugging Face over IPv4.</summary>
[TestFixture]
public sealed class DualStackConnectorTests
{
    private static readonly IPAddress[] HubAddresses =
    [
        IPAddress.Parse("2600:9000:247e:5400:17:b174:6d00:93a1"), IPAddress.Parse("2600:9000:247e:5600:17:b174:6d00:93a1"),
        IPAddress.Parse("108.158.173.37"), IPAddress.Parse("108.158.173.38")
    ];

    [Test]
    public void AddressFamiliesAlternateStartingWithTheResolverFirstChoice()
    {
        var ordered = DualStackConnector.Interleave(HubAddresses);
        Assert.That(ordered.Select(address => address.AddressFamily), Is.EqualTo(new[]
            { AddressFamily.InterNetworkV6, AddressFamily.InterNetwork, AddressFamily.InterNetworkV6, AddressFamily.InterNetwork }));
    }

    [Test]
    public async Task BlackholedIpv6FallsBackToIpv4WithoutWaitingForTheTcpTimeout()
    {
        var attempted = new List<IPEndPoint>();
        var winner = new MemoryStream();
        var watch = Stopwatch.StartNew();

        await using var stream = await DualStackConnector.ConnectAsync("huggingface.co", 443, (_, _) => Task.FromResult(HubAddresses),
            async (endpoint, token) =>
            {
                lock (attempted) attempted.Add(endpoint);
                if (endpoint.AddressFamily == AddressFamily.InterNetworkV6) await Task.Delay(Timeout.Infinite, token);
                return winner;
            }, TimeSpan.FromMilliseconds(50), CancellationToken.None);

        Assert.That(stream, Is.SameAs(winner));
        Assert.That(watch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(1)));
        Assert.That(attempted[0].Address, Is.EqualTo(HubAddresses[0]));
        Assert.That(attempted[1].Address, Is.EqualTo(HubAddresses[2]));
    }

    [Test]
    public async Task AFailedAttemptStartsTheNextAddressImmediately()
    {
        var watch = Stopwatch.StartNew();
        var winner = new MemoryStream();

        await using var stream = await DualStackConnector.ConnectAsync("hub", 443, (_, _) => Task.FromResult(HubAddresses),
            (endpoint, _) => endpoint.Address.Equals(HubAddresses[3]) ? Task.FromResult<Stream>(winner)
                : Task.FromException<Stream>(new SocketException((int)SocketError.NetworkUnreachable)),
            TimeSpan.FromMinutes(5), CancellationToken.None);

        Assert.That(stream, Is.SameAs(winner));
        Assert.That(watch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(5)), "Failures must not wait for the attempt delay.");
    }

    [Test]
    public void EveryAttemptFailingReportsTheSocketError()
    {
        var failure = Assert.ThrowsAsync<SocketException>(async () => await DualStackConnector.ConnectAsync("hub", 443, (_, _) => Task.FromResult(HubAddresses),
            (_, _) => Task.FromException<Stream>(new SocketException((int)SocketError.ConnectionRefused)), TimeSpan.FromMilliseconds(10), CancellationToken.None))!;
        Assert.That(failure.SocketErrorCode, Is.EqualTo(SocketError.ConnectionRefused));
        Assert.ThrowsAsync<SocketException>(async () => await DualStackConnector.ConnectAsync("hub", 443, (_, _) => Task.FromResult(Array.Empty<IPAddress>()),
            (_, _) => throw new AssertionException("No address, no attempt."), TimeSpan.FromMilliseconds(10), CancellationToken.None));
    }

    [Test]
    public void CancellationStopsEveryPendingAttempt()
    {
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        var cancelled = 0;
        Assert.That(async () => await DualStackConnector.ConnectAsync("hub", 443, (_, _) => Task.FromResult(HubAddresses),
            async (_, token) =>
            {
                try { await Task.Delay(Timeout.Infinite, token); }
                finally { Interlocked.Increment(ref cancelled); }
                return Stream.Null;
            }, TimeSpan.FromMilliseconds(20), cancellation.Token), Throws.InstanceOf<OperationCanceledException>());
        Assert.That(() => Volatile.Read(ref cancelled), Is.EqualTo(HubAddresses.Length).After(2000, 20));
    }

    [Test]
    public async Task LosingConnectionsAreDisposed()
    {
        var slow = new TrackedStream();
        var release = new TaskCompletionSource();
        var fast = new MemoryStream();

        await using var stream = await DualStackConnector.ConnectAsync("hub", 443, (_, _) => Task.FromResult(HubAddresses[..2]),
            async (endpoint, _) =>
            {
                if (!endpoint.Address.Equals(HubAddresses[0])) return fast;
                await release.Task;
                return slow;
            }, TimeSpan.FromMilliseconds(10), CancellationToken.None);
        release.SetResult();

        Assert.That(stream, Is.SameAs(fast));
        Assert.That(() => slow.Disposed, Is.True.After(2000, 20));
    }

    private sealed class TrackedStream : MemoryStream
    {
        public bool Disposed { get; private set; }
        protected override void Dispose(bool disposing) { Disposed = true; base.Dispose(disposing); }
    }
}
