using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using System.Net;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class HuggingFaceModelSourcePortTestHubHandler(string data, string repository, string revision, string blobSha1, string abcSha256) : HttpMessageHandler
{
    public string Data { get; set; } = data;
    public int ConfigDownloads { get; private set; }
    public int FileDownloads { get; private set; }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var url = request.RequestUri!.AbsoluteUri;
        if (url == $"https://hf.test/api/models/{repository}") return Task.FromResult(Json(new { sha = revision }));
        if (url == $"https://hf.test/api/models/{repository}/tree/{revision}?recursive=true")
            return Task.FromResult(Json(new object[]
            {
                new { type = "file", oid = blobSha1, size = 6, path = "int4/genai_config.json" },
                new { type = "file", oid = new string('2', 40), size = 3, path = "int4/model.onnx.data", lfs = new { oid = abcSha256 } }
            }));

        if (url.EndsWith("/int4/genai_config.json", StringComparison.Ordinal))
        {
            ConfigDownloads++;
            return Task.FromResult(Text("hello\n"));
        }
        if (url.EndsWith("/int4/model.onnx.data", StringComparison.Ordinal))
        {
            FileDownloads++;
            return Task.FromResult(Text(Data));
        }
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    private static HttpResponseMessage Json(object value) =>
        new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json") };
    private static HttpResponseMessage Text(string value) => new(HttpStatusCode.OK) { Content = new ByteArrayContent(Encoding.ASCII.GetBytes(value)) };
}
