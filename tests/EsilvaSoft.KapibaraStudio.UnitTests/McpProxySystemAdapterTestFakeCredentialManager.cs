using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class McpProxySystemAdapterTestFakeCredentialManager : IWindowsCredentialManagerNative
{
    public int ReadError { get; init; }
    public byte[]? ReadBytes { get; set; } = [];
    public Action? OnRead { get; init; }
    public string? LastTarget { get; private set; }
    public int ReadCalls { get; private set; }
    public int Read(string targetName, out byte[]? secret)
    {
        LastTarget = targetName;
        ReadCalls++;
        OnRead?.Invoke();
        secret = ReadBytes;
        return ReadError;
    }
    public int Write(string targetName, byte[] secret) => throw new AssertionException("O leitor não deve escrever credenciais.");
    public int Delete(string targetName) => throw new AssertionException("O leitor não deve excluir credenciais.");
}
