using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using System.Net;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class HuggingFaceModelSourceTestsHubFixture : IDisposable
{
    private readonly SyntheticDirectory _root = new();

    public HuggingFaceModelSourceTestsHubFixture()
    {
        Directory.CreateDirectory(Models);
        foreach (var variant in new[] { "int4", "int8" })
        {
            Content[$"{variant}/genai_config.json"] = "hello\n";
            Content[$"{variant}/model.onnx.data"] = "abc";
        }
    }

    public string Models => Path.Combine(_root.Path, "Models");
    public Dictionary<string, string> Content { get; } = new(StringComparer.Ordinal);
    public Dictionary<string, int> Requests { get; } = new(StringComparer.Ordinal);

    public HuggingFaceModelSource Source(params RemoteModelRepository[] repositories) =>
        new(new RemoteModelStorage(), repositories.Length == 0 ? [HuggingFaceModelSourceTests.Configured] : repositories, new HuggingFaceModelSourceTestsHandler(this), new Uri("https://hf.test/"));

    public HttpResponseMessage Respond(Uri uri)
    {
        var url = uri.AbsoluteUri;
        if (url == $"https://hf.test/api/models/{HuggingFaceModelSourceTests.Repository}")
            return Json(new { sha = HuggingFaceModelSourceTests.Revision, cardData = new { license_name = "deepseek-license" } });
        if (url == $"https://hf.test/api/models/{HuggingFaceModelSourceTests.Repository}/tree/{HuggingFaceModelSourceTests.Revision}?recursive=true")
            return Json(new object[]
            {
                new { type = "directory", oid = new string('0', 40), size = 0, path = "int4" },
                new { type = "file", oid = HuggingFaceModelSourceTests.HelloBlobSha1, size = 6, path = "README.md" },
                Blob("int4/genai_config.json"), Lfs("int4/model.onnx.data"),
                Blob("int8/genai_config.json"), Lfs("int8/model.onnx.data"),
                Blob("docs/notes.md"), Blob("int4/../escape.txt")
            });
        var prefix = $"https://hf.test/{HuggingFaceModelSourceTests.Repository}/resolve/{HuggingFaceModelSourceTests.Revision}/";
        if (url.StartsWith(prefix, StringComparison.Ordinal))
        {
            var path = Uri.UnescapeDataString(url[prefix.Length..]);
            Requests[path] = Requests.GetValueOrDefault(path) + 1;
            if (Content.TryGetValue(path, out var body)) return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Encoding.ASCII.GetBytes(body)) };
        }
        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    public void Dispose() => _root.Dispose();

    private static object Blob(string path) => new { type = "file", oid = HuggingFaceModelSourceTests.HelloBlobSha1, size = 6, path };
    private static object Lfs(string path) => new { type = "file", oid = new string('2', 40), size = 3, path, lfs = new { oid = HuggingFaceModelSourceTests.AbcSha256, size = 3, pointerSize = 130 } };
    private static HttpResponseMessage Json(object value) =>
        new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json") };
}
