using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.SystemAdapters;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class StagedHubHandler(string repository, IReadOnlyDictionary<string, StagedFile> entries) : HttpMessageHandler
{
    private const string Revision = "0123456789abcdef0123456789abcdef01234567";

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var url = request.RequestUri!.AbsoluteUri;
        if (url == $"https://stage.test/api/models/{repository}")
            return Task.FromResult(Json(new { sha = Revision, cardData = new { license = "test-stage" } }));
        if (url == $"https://stage.test/api/models/{repository}/tree/{Revision}?recursive=true")
            return Task.FromResult(Json(entries.Select(entry => new
            {
                type = "file", path = entry.Key, oid = new string('0', 40), size = entry.Value.Length,
                lfs = new { oid = entry.Value.Sha256, size = entry.Value.Length }
            }).ToArray()));
        var prefix = $"https://stage.test/{repository}/resolve/{Revision}/";
        if (url.StartsWith(prefix, StringComparison.Ordinal) && entries.TryGetValue(Uri.UnescapeDataString(url[prefix.Length..]), out var file))
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(File.OpenRead(file.Path)) });
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    private static HttpResponseMessage Json(object value) =>
        new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json") };
}
