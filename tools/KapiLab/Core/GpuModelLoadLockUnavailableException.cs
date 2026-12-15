using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed class GpuModelLoadLockUnavailableException : IOException
{
    public GpuModelLoadLockUnavailableException(string lockPath, Exception innerException)
        : base("Já existe uma carga de modelo mantendo o lock do KapiLab.", innerException)
    {
        LockPath = lockPath;
    }

    public string LockPath { get; }
}
