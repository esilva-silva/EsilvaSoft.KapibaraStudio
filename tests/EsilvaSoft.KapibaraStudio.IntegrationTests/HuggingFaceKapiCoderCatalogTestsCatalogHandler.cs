using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using System.Net;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class HuggingFaceKapiCoderCatalogTestsCatalogHandler : HttpMessageHandler
{
    // Revisions and license match public metadata; sizes and file hashes below are synthetic.
    public bool IncludeOnnx { get; init; }
    public bool MissingSmall { get; init; }
    public bool OverflowSmallWeightSizes { get; init; }
    public string? CustomRepository { get; init; }
    public List<string> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Assert.That(request.Headers.Authorization, Is.Null);
        var relative = request.RequestUri!.PathAndQuery.TrimStart('/');
        lock (Requests) Requests.Add(relative); // Repositories are listed in parallel.
        foreach (var repository in new[] { HuggingFaceKapiCoderCatalogTests.Small, HuggingFaceKapiCoderCatalogTests.Nano, CustomRepository }.OfType<string>())
        {
            if (repository == HuggingFaceKapiCoderCatalogTests.Small && MissingSmall) continue;
            var revision = repository == HuggingFaceKapiCoderCatalogTests.Small ? HuggingFaceKapiCoderCatalogTests.SmallRevision : HuggingFaceKapiCoderCatalogTests.NanoRevision;
            if (relative == $"api/models/{repository}")
                return Task.FromResult(Json(new { sha = revision, cardData = new { license = "apache-2.0" } }));
            if (relative != $"api/models/{repository}/tree/{revision}?recursive=true") continue;
            var tree = new List<object>
            {
                Blob("README.md", 6), Blob("config.json", 6), Blob("tokenizer.json", 6),
                Blob("../escape.safetensors", 100_000)
            };
            if (repository == HuggingFaceKapiCoderCatalogTests.Small)
            {
                tree.Add(Blob("model.safetensors", 1_234));
                if (OverflowSmallWeightSizes) tree.Add(Blob("extra.safetensors", long.MaxValue));
            }
            else
            {
                tree.Add(Blob("model-00001-of-00002.safetensors", 400));
                tree.Add(Blob("model-00002-of-00002.safetensors", 167));
            }
            if (repository == HuggingFaceKapiCoderCatalogTests.Small && IncludeOnnx)
            {
                tree.Add(Blob("int4/genai_config.json", 6));
                tree.Add(new { type = "file", oid = new string('2', 40), size = 3, path = "int4/model.onnx.data", lfs = new { oid = HuggingFaceKapiCoderCatalogTests.AbcSha256 } });
            }
            return Task.FromResult(Json(tree));
        }
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    private static object Blob(string path, long size) => new { type = "file", oid = HuggingFaceKapiCoderCatalogTests.BlobSha1, size, path };
    private static HttpResponseMessage Json(object value) =>
        new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json") };
}
