using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using System.Net;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;


/// <summary>Synthetic public hub responses; the export repositories do not need to be published to exercise the catalog.</summary>
internal sealed class KapiCoderOnnxCatalogHandler : HttpMessageHandler
{
    internal static string NanoRevision => KapiCatalog.Mist.Revision!;
    private static string SmallRevision => KapiCatalog.Stream.Revision!;
    private const string BlobSha1 = "ce013625030ba8dba906f756967f9e9ca394464a";
    private const string AbcSha256 = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
    private static readonly string[] NanoFolders = ["dml-fp16", "cpu-int8", "cpu-int4"];
    private static readonly string[] SmallFolders = ["dml-fp16", "cpu-int8"];
    private static readonly string[] Families = ["Nano", "Small"];
    public bool UseRepresentativePackageSizes { get; init; }
    public bool WrongAgentRevision { get; init; }
    public List<string> Requests { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Assert.That(request.Headers.Authorization, Is.Null);
        var relative = request.RequestUri!.PathAndQuery.TrimStart('/');
        lock (Requests) Requests.Add(relative); // Repositories are listed in parallel.
        if (AgentResponse(relative, AgentModelPublications.LiteRepository, AgentModelPublications.LiteRevision, "River", WrongAgentRevision) is { } agent) return Task.FromResult(agent);
        if (AgentResponse(relative, AgentModelPublications.OptionBRepository, AgentModelPublications.OptionBRevision, "Agent-B", wrongRevision: false) is { } optionB) return Task.FromResult(optionB);
        foreach (var family in Families)
        {
            var repository = family == "Nano" ? KapiCatalog.Mist.Repository : KapiCatalog.Stream.Repository;
            var revision = family == "Nano" ? NanoRevision : SmallRevision;
            if (relative == $"api/models/{repository}/revision/{revision}")
                return Task.FromResult(Json(new { sha = revision, cardData = new { license = "apache-2.0" } }));
            if (relative == $"api/models/{repository}/tree/{revision}?recursive=true" || relative == $"api/models/{repository}/tree/{revision}/dml-fp16?recursive=true")
            {
                var folders = family == "Nano" ? NanoFolders : SmallFolders;
                var tree = folders.SelectMany(folder => new object[]
                {
                    new { type = "file", path = folder + "/genai_config.json", size = 6, oid = BlobSha1 },
                    new { type = "file", path = folder + "/model.onnx.data", size = UseRepresentativePackageSizes ? RepresentativePackageSize(family, folder) - 6 : 3, oid = new string('a', 40), lfs = new { oid = AbcSha256 } }
                });
                return Task.FromResult(Json(tree));
            }
            if (relative.StartsWith($"{repository}/resolve/{revision}/", StringComparison.Ordinal))
            {
                if (UseRepresentativePackageSizes) throw new InvalidOperationException("The UI fixture lists metadata only; model downloads are not allowed.");
                var body = relative.EndsWith("/genai_config.json", StringComparison.Ordinal) ? "hello\n" : "abc";
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Encoding.ASCII.GetBytes(body)) });
            }
        }
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
    }

    // Agent repositories are pinned: metadata is read at /revision/{sha} and the tree at that same commit (River lists only
    // its dml-fp16 folder). Ocean Classic left the hub; River 1.3 is the served agent beside Ocean.
    private HttpResponseMessage? AgentResponse(string relative, string repository, string revision, string family, bool wrongRevision)
    {
        if (relative == $"api/models/{repository}/revision/{revision}")
            return Json(new { sha = wrongRevision ? new string('3', 40) : revision, cardData = new { license = "apache-2.0" } });
        if (relative == $"api/models/{repository}/tree/{revision}?recursive=true" || relative == $"api/models/{repository}/tree/{revision}/dml-fp16?recursive=true")
            return Json(new object[]
            {
                new { type = "file", path = "README.md", size = 6, oid = BlobSha1 },
                new { type = "file", path = "dml-fp16/genai_config.json", size = 6, oid = BlobSha1 },
                new { type = "file", path = "dml-fp16/model.onnx.data", size = UseRepresentativePackageSizes ? RepresentativePackageSize(family, "dml-fp16") - 6 : 3, oid = new string('a', 40), lfs = new { oid = AbcSha256 } }
            });
        if (!relative.StartsWith($"{repository}/resolve/{revision}/dml-fp16/", StringComparison.Ordinal)) return null;
        if (UseRepresentativePackageSizes) throw new InvalidOperationException("The UI fixture lists metadata only; model downloads are not allowed.");
        var body = relative.EndsWith("/genai_config.json", StringComparison.Ordinal) ? "hello\n" : "abc";
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(Encoding.ASCII.GetBytes(body)) };
    }

    // Totals represent the staged package snapshots for UI sizing. These are synthetic tree entries, not individual file sizes or weights.
    private static long RepresentativePackageSize(string family, string folder) => (family, folder) switch
    {
        ("Nano", "cpu-int4") => 410_666_723,
        ("Nano", "cpu-int8") => 1_123_062_556,
        ("Nano", "dml-fp16") => 1_005_607_530,
        ("Small", "cpu-int8") => 2_703_298_435,
        ("Small", "dml-fp16") => 3_107_611_211,
        ("River", "dml-fp16") => 3_467_833_966,
        ("Agent-B", "dml-fp16") => 8_128_309_617,
        _ => throw new ArgumentOutOfRangeException(nameof(folder))
    };

    private static HttpResponseMessage Json(object value) =>
        new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json") };
}
