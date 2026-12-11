using System.Net;
using System.Net.Sockets;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

/// <summary>Real loopback sockets: the dual-stack race still reaches IPv4 when the IPv6 attempt cannot connect.</summary>
[TestFixture, Category("Integration")]
public sealed class DualStackConnectorIntegrationTests
{
    [Test]
    public async Task RealSocketsReachTheLoopbackListenerPastAnUnusedIpv6Address()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var accept = listener.AcceptTcpClientAsync();

        // ::1 on that port has no listener (refused) or no IPv6 at all; either way 127.0.0.1 must answer.
        await using var stream = await DualStackConnector.ConnectAsync("localhost", port,
            (_, _) => Task.FromResult(new[] { IPAddress.IPv6Loopback, IPAddress.Loopback }), RealConnectAsync, DualStackConnector.AttemptDelay, CancellationToken.None);
        using var accepted = await accept.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.That(stream, Is.InstanceOf<NetworkStream>());
        Assert.That(accepted.Connected, Is.True);
    }

    private static async Task<Stream> RealConnectAsync(IPEndPoint endpoint, CancellationToken cancellationToken)
    {
        var socket = new Socket(endpoint.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
        try
        {
            await socket.ConnectAsync(endpoint, cancellationToken);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
