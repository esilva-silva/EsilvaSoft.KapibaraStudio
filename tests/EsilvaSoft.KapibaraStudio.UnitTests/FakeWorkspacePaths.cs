using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Application;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class FakeWorkspacePaths : ILocalWorkspacePaths
{
    public int ModelsRequests { get; private set; }
    public string GetModelsDirectory() { ModelsRequests++; return "/models"; }
    public string GetDatabasePath() => throw new AssertionException("The model catalog must not request the database path.");
    public string GetUpdatesDirectory() => throw new AssertionException("The model catalog must not request updates.");
    public string GetExportsDirectory() => throw new AssertionException("The model catalog must not request exports.");
}
