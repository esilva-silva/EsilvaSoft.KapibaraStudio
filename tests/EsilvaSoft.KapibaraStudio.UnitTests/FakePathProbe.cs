using System.Reflection;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FakePathProbe(bool fileExists) : IAgentWorkspacePathProbe
{
    public int FileExistCalls { get; private set; }
    public string? LastFilePath { get; private set; }
    public bool DirectoryExists(string fullPath) => throw new AssertionException("Só FileExists deve ser consultado.");
    public bool FileExists(string fullPath)
    {
        FileExistCalls++;
        LastFilePath = fullPath;
        return fileExists;
    }
    public bool TraversesLink(string fullPath, string? workspaceRoot) => throw new AssertionException("A probe não deve inspecionar links.");
}
