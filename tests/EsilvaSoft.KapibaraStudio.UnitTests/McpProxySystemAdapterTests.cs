using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture, Category("Unit")]
public sealed class McpProxySystemAdapterTests
{
    [Test]
    public async Task WindowsReaderUsesVersionedTargetAndClearsManagedCopy()
    {
        var native = new McpProxySystemAdapterTestFakeCredentialManager { ReadBytes = Encoding.UTF8.GetBytes("synthetic-proof") };
        var store = new WindowsClientTransportCredentialStore(native, () => true);
        var reference = new SecretReference(Guid.Parse("d6fd7c7f-7c50-4acd-a47a-c446ee3f3bb4"));

        var proof = await store.ReadAsync(reference, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(proof, Is.EqualTo("synthetic-proof"));
            Assert.That(native.LastTarget, Is.EqualTo($"EsilvaSoft.KapibaraStudio/secret/{reference.Id:N}/v{reference.Version}"));
            Assert.That(native.ReadCalls, Is.EqualTo(1));
            Assert.That(native.ReadBytes, Is.All.Zero);
        });
    }

    [TestCase(1168)]
    [TestCase(5)]
    public async Task MissingOrDeniedCredentialFailsClosed(int error)
    {
        var native = new McpProxySystemAdapterTestFakeCredentialManager { ReadError = error, ReadBytes = Encoding.UTF8.GetBytes("secret") };
        var store = new WindowsClientTransportCredentialStore(native, () => true);

        var proof = await store.ReadAsync(new SecretReference(Guid.NewGuid()), CancellationToken.None);

        Assert.That(proof, Is.Null);
        Assert.That(native.ReadBytes, Is.All.Zero);
    }

    [Test]
    public async Task MalformedCredentialIsNotReturnedAndItsBufferIsCleared()
    {
        var native = new McpProxySystemAdapterTestFakeCredentialManager { ReadBytes = [0xc3, 0x28] };
        var store = new WindowsClientTransportCredentialStore(native, () => true);

        var proof = await store.ReadAsync(new SecretReference(Guid.NewGuid()), CancellationToken.None);

        Assert.That(proof, Is.Null);
        Assert.That(native.ReadBytes, Is.All.Zero);
    }

    [Test]
    public async Task UnsupportedPlatformDoesNotCallNativeReader()
    {
        var native = new McpProxySystemAdapterTestFakeCredentialManager();
        var store = new WindowsClientTransportCredentialStore(native, () => false);

        var proof = await store.ReadAsync(new SecretReference(Guid.NewGuid()), CancellationToken.None);

        Assert.That(proof, Is.Null);
        Assert.That(native.ReadCalls, Is.Zero);
    }

    [Test]
    public void CancellationAfterNativeReadClearsBufferBeforeReturning()
    {
        using var cancellation = new CancellationTokenSource();
        var native = new McpProxySystemAdapterTestFakeCredentialManager
        {
            ReadBytes = Encoding.UTF8.GetBytes("synthetic-proof"),
            OnRead = cancellation.Cancel
        };
        var store = new WindowsClientTransportCredentialStore(native, () => true);

        Assert.ThrowsAsync<OperationCanceledException>(() => store.ReadAsync(new SecretReference(Guid.NewGuid()), cancellation.Token));
        Assert.That(native.ReadBytes, Is.All.Zero);
    }

    [Test]
    public void CompositionUsesInjectedPlatformAndKeepsLocalTransportReplaceable()
    {
        var fakePlatform = new McpProxySystemAdapterTestFakePlatform(IsWindows: false, IsLinux: true);
        var fakeTransport = new McpProxySystemAdapterTestFakeTransport();
        var fakeCredentials = new FakeCredentialStore();
        var fakeConsole = new FakeConsole();
        var adapters = McpProxySystemAdapters.Create(fakePlatform, fakeTransport, fakeCredentials, fakeConsole);

        Assert.Multiple(() =>
        {
            Assert.That(adapters.Credentials, Is.SameAs(fakeCredentials));
            Assert.That(adapters.Transport, Is.SameAs(fakeTransport));
            Assert.That(adapters.Console, Is.SameAs(fakeConsole));
        });
    }

    [TestCase(true, false, typeof(WindowsClientTransportCredentialStore))]
    [TestCase(false, true, typeof(LinuxClientTransportCredentialStore))]
    [TestCase(false, false, typeof(UnavailableClientTransportCredentialStore))]
    public void CompositionSelectsCredentialReaderFromInjectedPlatform(bool isWindows, bool isLinux, Type expectedCredentials)
    {
        var adapters = McpProxySystemAdapters.Create(new McpProxySystemAdapterTestFakePlatform(isWindows, isLinux), new McpProxySystemAdapterTestFakeTransport());

        Assert.That(adapters.Credentials, Is.TypeOf(expectedCredentials));
    }

    [Test]
    public async Task UnavailableReaderReturnsNoProofAndHonorsCancellation()
    {
        var store = new UnavailableClientTransportCredentialStore();
        var reference = new SecretReference(Guid.NewGuid());
        Assert.That(await store.ReadAsync(reference, CancellationToken.None), Is.Null);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.ThrowsAsync<OperationCanceledException>(() => store.ReadAsync(reference, cancellation.Token));
    }
}
