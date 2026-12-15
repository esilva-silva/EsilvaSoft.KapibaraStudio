using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed record OperationEnvironmentMemoryTestFakePlatform(bool IsWindows) : IHostPlatformSnapshot
{
    public bool IsLinux => !IsWindows;
}
