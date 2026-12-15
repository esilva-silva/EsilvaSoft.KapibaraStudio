using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Broker;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class ExistingPathProbe : IAgentWorkspacePathProbe
{
    public bool DirectoryExists(string fullPath) => false;
    public bool FileExists(string fullPath) => true;
    public bool TraversesLink(string fullPath, string? workspaceRoot) => false;
}
