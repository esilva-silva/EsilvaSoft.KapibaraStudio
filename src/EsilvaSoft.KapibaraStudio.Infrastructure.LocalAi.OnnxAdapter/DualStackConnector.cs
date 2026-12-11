using System.Net;
using System.Net.Sockets;
using System.Runtime.ExceptionServices;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

/// <summary>
/// Simplified Happy Eyeballs (RFC 8305) for <see cref="SocketsHttpHandler.ConnectCallback"/>: IPv6 and IPv4 addresses are
/// interleaved and a new attempt starts every 250 ms (or right after a failure) while earlier ones keep running; the first
/// connection wins. The default handler tries addresses one after another, so a network whose IPv6 route silently drops
/// packets never reaches IPv4 before the listing times out.
/// </summary>
internal static class DualStackConnector
{
    internal static readonly TimeSpan AttemptDelay = TimeSpan.FromMilliseconds(250);

    public static SocketsHttpHandler CreateHandler() => new()
    {
        ConnectCallback = ConnectAsync,
        PooledConnectionLifetime = TimeSpan.FromMinutes(5)
    };

    public static ValueTask<Stream> ConnectAsync(SocketsHttpConnectionContext context, CancellationToken cancellationToken) =>
        ConnectAsync(context.DnsEndPoint.Host, context.DnsEndPoint.Port, static (host, token) => Dns.GetHostAddressesAsync(host, token),
            ConnectSocketAsync, AttemptDelay, cancellationToken);

    internal static async ValueTask<Stream> ConnectAsync(string host, int port, Func<string, CancellationToken, Task<IPAddress[]>> resolve,
        Func<IPEndPoint, CancellationToken, Task<Stream>> connect, TimeSpan attemptDelay, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host);
        ArgumentNullException.ThrowIfNull(resolve);
        ArgumentNullException.ThrowIfNull(connect);
        var addresses = IPAddress.TryParse(host, out var literal) ? [literal] : await resolve(host, cancellationToken).ConfigureAwait(false);
        var ordered = Interleave(addresses);
        if (ordered.Count == 0) throw new SocketException((int)SocketError.HostNotFound);

        using var attempts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var pending = new List<Task<Stream>>();
        var failures = new List<Exception>();
        var next = 0;
        Task? delay = null;
        try
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (next < ordered.Count && (delay is null || delay.IsCompleted))
                {
                    pending.Add(connect(new IPEndPoint(ordered[next++], port), attempts.Token));
                    delay = next < ordered.Count ? Task.Delay(attemptDelay, attempts.Token) : null;
                    continue;
                }
                if (pending.Count == 0) break;
                var waiting = new List<Task>(pending);
                if (delay is not null) waiting.Add(delay);
                var completed = await Task.WhenAny(waiting).ConfigureAwait(false);
                if (completed == delay) continue;
                var attempt = (Task<Stream>)completed;
                pending.Remove(attempt);
                if (attempt.IsCompletedSuccessfully) return attempt.Result;
                failures.Add(attempt.Exception?.InnerException ?? new OperationCanceledException(attempts.Token));
                // A failed attempt frees its slot: the next address starts now instead of waiting for the timer.
                delay = null;
            }
        }
        finally
        {
            attempts.Cancel();
            foreach (var loser in pending) _ = DisposeWhenDoneAsync(loser);
        }
        cancellationToken.ThrowIfCancellationRequested();
        var failure = failures.FirstOrDefault(exception => exception is SocketException) ?? failures.FirstOrDefault();
        if (failure is not null) ExceptionDispatchInfo.Capture(failure).Throw();
        throw new SocketException((int)SocketError.HostUnreachable);
    }

    /// <summary>Alternates address families, starting with the family the resolver listed first.</summary>
    internal static IReadOnlyList<IPAddress> Interleave(IReadOnlyList<IPAddress> addresses)
    {
        if (addresses.Count == 0) return [];
        var first = addresses[0].AddressFamily;
        var preferred = new Queue<IPAddress>(addresses.Where(address => address.AddressFamily == first));
        var other = new Queue<IPAddress>(addresses.Where(address => address.AddressFamily != first));
        var result = new List<IPAddress>(addresses.Count);
        while (preferred.Count > 0 || other.Count > 0)
        {
            if (preferred.Count > 0) result.Add(preferred.Dequeue());
            if (other.Count > 0) result.Add(other.Dequeue());
        }
        return result;
    }

    private static async Task<Stream> ConnectSocketAsync(IPEndPoint endpoint, CancellationToken cancellationToken)
    {
        var socket = new Socket(endpoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(endpoint, cancellationToken).ConfigureAwait(false);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    private static async Task DisposeWhenDoneAsync(Task<Stream> attempt)
    {
        try { await (await attempt.ConfigureAwait(false)).DisposeAsync().ConfigureAwait(false); }
        catch (Exception) { /* A losing attempt that failed or was cancelled has nothing to release. */ }
    }
}
