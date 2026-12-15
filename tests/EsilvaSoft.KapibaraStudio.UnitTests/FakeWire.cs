using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using Tmds.DBus.Protocol;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FakeWire : ISecretServiceWire
{
    private readonly SecretServiceCryptography _server = new([3]);
    public CancellationToken Token { get; set; }
    public bool Disposed { get; private set; }
    public bool Missing { get; init; }
    public bool Ambiguous { get; init; }
    public bool Locked { get; set; }
    public bool Relock { get; init; }
    public bool Dismissed { get; init; }
    public bool CreatePrompt { get; init; }
    public bool DeletePrompt { get; init; }
    public bool Created { get; private set; }
    public bool WaitAtSearch { get; init; }
    public Exception? ReadFailure { get; init; }
    public Action? AfterWrite { get; init; }
    public byte[] Plaintext { get; init; } = Encoding.UTF8.GetBytes("credencial-á");
    public string DefaultCollection { get; init; } = "/collection";
    public TaskCompletionSource SearchStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public int SessionCalls { get; private set; }
    public int PromptCalls { get; private set; }
    public int UnlockCalls { get; private set; }
    public int DeleteCalls { get; private set; }
    public IReadOnlyDictionary<string, string>? Attributes { get; private set; }
    public SecretServiceSecret? LastSecret { get; private set; }
    public byte[]? CiphertextWrite { get; private set; }
    public string? DecryptedWrite { get; private set; }

    public Task ConnectAsync() => Task.CompletedTask;
    public Task<string> ReadDefaultCollectionAsync() => Task.FromResult(DefaultCollection);
    public async Task<SecretServiceSearch> SearchAsync(IReadOnlyDictionary<string, string> attributes)
    {
        Attributes = attributes;
        SearchStarted.TrySetResult();
        if (WaitAtSearch)
        {
            await Task.Delay(Timeout.Infinite, Token);
        }

        return new SecretServiceSearch(Missing ? [] : Ambiguous ? ["/item", "/other"] : ["/item"], []);
    }

    public Task<SecretServiceSession> OpenSessionAsync(byte[] publicKey)
    {
        SessionCalls++;
        _server.Establish(publicKey);
        return Task.FromResult(new SecretServiceSession("/session", _server.PublicKey));
    }

    public Task<bool> IsLockedAsync(string path, bool collection) => Task.FromResult(Locked);
    public Task<SecretServiceUnlock> UnlockAsync(string path)
    {
        UnlockCalls++;
        return Task.FromResult(new SecretServiceUnlock([], "/prompt"));
    }
    public Task<SecretServicePromptResult> PromptAsync(string path)
    {
        PromptCalls++;
        Locked = Relock;
        return Task.FromResult(new SecretServicePromptResult(Dismissed, "/created", ["/item"]));
    }

    public Task<SecretServiceSecret> GetSecretAsync(string item, string session)
    {
        if (ReadFailure is not null)
        {
            return Task.FromException<SecretServiceSecret>(ReadFailure);
        }

        LastSecret = _server.Encrypt(session, Plaintext);
        return Task.FromResult(LastSecret);
    }

    public Task SetSecretAsync(string item, SecretServiceSecret secret)
    {
        LastSecret = secret;
        CiphertextWrite = (byte[])secret.Value.Clone();
        var plaintext = _server.Decrypt("/session", secret);
        try { DecryptedWrite = Encoding.UTF8.GetString(plaintext); }
        finally { CryptographicOperations.ZeroMemory(plaintext); }
        AfterWrite?.Invoke();
        return Task.CompletedTask;
    }

    public async Task<SecretServiceCreated> CreateItemAsync(string collection, IReadOnlyDictionary<string, string> attributes, SecretServiceSecret secret)
    {
        Created = true;
        await SetSecretAsync("/created", secret);
        return new SecretServiceCreated(CreatePrompt ? "/" : "/created", CreatePrompt ? "/prompt" : "/");
    }

    public Task<string> DeleteAsync(string item)
    {
        DeleteCalls++;
        return Task.FromResult(DeletePrompt ? "/prompt" : "/");
    }

    public ValueTask DisposeAsync()
    {
        Disposed = true;
        _server.Dispose();
        CryptographicOperations.ZeroMemory(Plaintext);
        return ValueTask.CompletedTask;
    }
}
