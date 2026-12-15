using System.Text;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class WindowsCredentialSecretStoreTestFakeCredentialManager : IWindowsCredentialManagerNative
{
    public int ReadError { get; init; }
    public int WriteError { get; init; }
    public int DeleteError { get; init; }
    public byte[]? ReadBytes { get; init; } = [];
    public Action? OnRead { get; init; }
    public Action? OnWrite { get; init; }
    public Action? OnDelete { get; init; }
    public string? LastTarget { get; private set; }
    public byte[]? LastWriteBytes { get; private set; }
    public byte[]? ObservedWriteBuffer { get; private set; }
    public byte[]? LastReadBytes { get; private set; }
    public int ReadCalls { get; private set; }
    public int WriteCalls { get; private set; }
    public int DeleteCalls { get; private set; }

    public int Read(string targetName, out byte[]? secret)
    {
        LastTarget = targetName;
        ReadCalls++;
        OnRead?.Invoke();
        secret = ReadBytes;
        LastReadBytes = secret;
        return ReadError;
    }

    public int Write(string targetName, byte[] secret)
    {
        LastTarget = targetName;
        WriteCalls++;
        ObservedWriteBuffer = secret;
        LastWriteBytes = secret.ToArray();
        OnWrite?.Invoke();
        return WriteError;
    }

    public int Delete(string targetName)
    {
        LastTarget = targetName;
        DeleteCalls++;
        OnDelete?.Invoke();
        return DeleteError;
    }
}
