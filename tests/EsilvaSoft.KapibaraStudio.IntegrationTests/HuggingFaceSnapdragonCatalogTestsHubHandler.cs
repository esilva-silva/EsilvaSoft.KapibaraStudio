using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using System.Net;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class HuggingFaceSnapdragonCatalogTestsHubHandler : HttpMessageHandler
{
    public bool WrongNanoRevision { get; init; }
    public bool MalformedPinnedHash { get; init; }
    public string? CorruptFile { get; init; }
    public List<string> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Assert.That(request.Headers.Authorization, Is.Null);
        var path = request.RequestUri!.PathAndQuery.TrimStart('/');
        // Repositories are listed in parallel.
        lock (Requests) Requests.Add(path);
        foreach (var family in HuggingFaceSnapdragonCatalogTests.Families)
        {
            var repository = $"esilva/KapiCoder-{family}-Mongo-ONNX";
            var main = family == "Mist" ? KapiCatalog.Mist.Revision! : KapiCatalog.Stream.Revision!;
            var pinned = family == "Mist" ? HuggingFaceSnapdragonCatalogTests.NanoRevision : HuggingFaceSnapdragonCatalogTests.SmallRevision;
            if (path == $"api/models/{repository}/revision/{main}") return Json(new { sha = main, cardData = new { license = "apache-2.0" } });
            if (path == $"api/models/{repository}/revision/{pinned}")
                return Json(new { sha = family == "Mist" && WrongNanoRevision ? main : pinned, cardData = new { license = "apache-2.0" } });
            if (path == $"api/models/{repository}/tree/{main}?recursive=true")
            {
                var folders = HuggingFaceSnapdragonCatalogTests.LegacyFolders.Where(folder => family == "Mist" || folder != "cpu-int4").Append(HuggingFaceSnapdragonCatalogTests.Folder);
                return Json(folders.SelectMany(folder => Files(folder, false)));
            }
            if (path == $"api/models/{repository}/tree/{pinned}/{HuggingFaceSnapdragonCatalogTests.Folder}?recursive=true")
                return Json(Files(HuggingFaceSnapdragonCatalogTests.Folder, MalformedPinnedHash).Concat(Files("unrelated-folder", false)));
            if (path.StartsWith($"{repository}/resolve/{pinned}/{HuggingFaceSnapdragonCatalogTests.Folder}/", StringComparison.Ordinal))
            {
                var config = path.EndsWith("/genai_config.json", StringComparison.Ordinal);
                var corrupt = CorruptFile is not null && path.EndsWith("/" + CorruptFile, StringComparison.Ordinal);
                var body = config ? corrupt ? "other\n" : "hello\n" : corrupt ? "xyz" : "abc";
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Encoding.ASCII.GetBytes(body)) });
            }
        }
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    // Bounded synthetic metadata: no real weight payload is downloaded by these tests.
    private static object[] Files(string folder, bool malformed) =>
    [
        new { type = "file", path = folder + "/genai_config.json", size = 6, oid = HuggingFaceSnapdragonCatalogTests.BlobHash },
        new { type = "file", path = folder + "/context_qnn.bin", size = 3, oid = new string('a', 40), lfs = new { oid = malformed ? "invalid" : HuggingFaceSnapdragonCatalogTests.LfsHash } }
    ];

    private static Task<HttpResponseMessage> Json(object value) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
    { Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json") });
}
