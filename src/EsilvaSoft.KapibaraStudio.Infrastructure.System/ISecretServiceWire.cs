using System.Security.Cryptography;
using EsilvaSoft.KapibaraStudio.Application;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;

// One wire instance belongs to one operation. Cancelling it disconnects only that operation.
internal interface ISecretServiceWire : IAsyncDisposable
{
    Task ConnectAsync();
    Task<string> ReadDefaultCollectionAsync();
    Task<SecretServiceSearch> SearchAsync(IReadOnlyDictionary<string, string> attributes);
    Task<SecretServiceSession> OpenSessionAsync(byte[] publicKey);
    Task<bool> IsLockedAsync(string path, bool collection);
    Task<SecretServiceUnlock> UnlockAsync(string path);
    Task<SecretServicePromptResult> PromptAsync(string path);
    Task<SecretServiceSecret> GetSecretAsync(string item, string session);
    Task SetSecretAsync(string item, SecretServiceSecret secret);
    Task<SecretServiceCreated> CreateItemAsync(string collection, IReadOnlyDictionary<string, string> attributes, SecretServiceSecret secret);
    Task<string> DeleteAsync(string item);
}
