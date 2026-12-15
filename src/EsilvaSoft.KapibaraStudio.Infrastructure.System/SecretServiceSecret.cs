using System.Security.Cryptography;
using EsilvaSoft.KapibaraStudio.Application;

namespace EsilvaSoft.KapibaraStudio.Infrastructure;


// Does not use record-generated ToString: even encrypted material stays out of diagnostics.
internal sealed class SecretServiceSecret(string session, byte[] parameters, byte[] value, string contentType) : IDisposable
{
    public string Session { get; } = session;
    public byte[] Parameters { get; } = parameters;
    public byte[] Value { get; } = value;
    public string ContentType { get; } = contentType;

    public void Dispose()
    {
        CryptographicOperations.ZeroMemory(Parameters);
        CryptographicOperations.ZeroMemory(Value);
    }
}
