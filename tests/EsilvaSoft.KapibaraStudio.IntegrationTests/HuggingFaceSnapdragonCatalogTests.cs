using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.SystemAdapters;
using System.Net;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, Category("Integration")]
public sealed class HuggingFaceSnapdragonCatalogTests
{
    private const string NanoRevision = "a85d11c9f8db2f4388836c991b292b1cdb160d39";
    private const string SmallRevision = "c03ba2339ba263a3881134d0acd3ee24e1a80717";
    private const string Folder = "htp-fim-exact-v1";
    private const string BlobHash = "ce013625030ba8dba906f756967f9e9ca394464a";
    private const string LfsHash = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
    private static readonly string[] LegacyFolders = ["cpu-int4", "cpu-int8", "dml-fp16"];
    private static readonly string[] ExpectedOrder = ["cpu-int4", "cpu-int8", "dml-fp16", "cpu-int8", "dml-fp16", Folder, Folder];
    private static readonly string[] Families = ["Mist", "Stream"];

    [Test, Explicit("Consulta somente metadados públicos dos dois commits HTP, sem baixar pesos."), Category("LocalModelIntegration")]
    public async Task PublicPinnedSnapdragonMetadataIsDownloadableButRequiresUnsupportedRuntime()
    {
        var repositories = HuggingFaceModelSource.DefaultRepositories.Where(repository => repository.VariantFolder == Folder).ToArray();
        using var source = new HuggingFaceModelSource(new RemoteModelStorage(), repositories);
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        var variants = await source.ListAsync(cancellation.Token);
        Assert.That(variants, Has.Count.EqualTo(2));
        foreach (var variant in variants)
        {
            Assert.That(variant.IsInstallable, Is.True);
            Assert.That(variant.RequiresUnsupportedRuntime, Is.True);
            Assert.That(variant.Variant, Is.EqualTo(Folder));
            Assert.That(variant.Files, Is.Not.Empty);
            Assert.That(variant.SizeBytes, Is.GreaterThan(0));
            Assert.That(variant.Files.All(file => file.GitBlobSha1 is { Length: 40 }), Is.True);
            TestContext.WriteLine($"{variant.Repository}@{variant.Revision}: {variant.Files.Count} arquivos, {variant.SizeBytes} bytes; instalação={variant.IsInstallable}");
        }
    }

    [TestCase("Mist", NanoRevision)]
    [TestCase("Stream", SmallRevision)]
    public async Task PublishedSnapdragonRevisionIsListedWithHashesAndAnExplicitRuntimeGate(string family, string revision)
    {
        using var handler = new HubHandler();
        using var source = new HuggingFaceModelSource(new RemoteModelStorage(), handler: handler);
        var variants = await source.ListAsync(CancellationToken.None);
        var repository = $"esilva/KapiCoder-{family}-Mongo-ONNX";
        var variant = variants.Single(item => item.Repository == repository && item.Variant == Folder);

        Assert.Multiple(() =>
        {
            Assert.That(variants.Select(item => item.Variant), Is.EqualTo(ExpectedOrder));
            Assert.That(variants[0].IsInstallable, Is.True);
            Assert.That(variants[0].Repository, Is.EqualTo("esilva/KapiCoder-Mist-Mongo-ONNX"));
            Assert.That(variant.Revision, Is.EqualTo(revision));
            Assert.That(variant.IsInstallable, Is.True);
            Assert.That(variant.RequiresUnsupportedRuntime, Is.True);
            Assert.That(variants[0].RequiresUnsupportedRuntime, Is.False);
            Assert.That(variant.HintKey, Is.EqualTo("remoteHintSnapdragonUnavailable"));
            Assert.That(variant.Hint, Does.Contain("experimental").And.Contain("runtime").And.Contain("download disponível"));
            Assert.That(variant.License, Is.EqualTo("apache-2.0"));
            Assert.That(variant.Family, Is.EqualTo($"KapiCoder-{family}-Mongo"));
            Assert.That(variant.BaseModelUrl, Is.EqualTo(new Uri($"https://huggingface.co/esilva/KapiCoder-{family}-Mongo")));
            Assert.That(variant.PageUrl, Is.EqualTo(new Uri($"https://huggingface.co/{repository}/tree/{revision}/{Folder}")));
            Assert.That(variant.SizeBytes, Is.EqualTo(9));
            Assert.That(variant.Files, Has.Count.EqualTo(2));
            Assert.That(variant.Files[0].GitBlobSha1, Is.EqualTo(BlobHash));
            Assert.That(variant.Files[1].Sha256, Is.EqualTo(LfsHash));
            Assert.That(source.RepositoryUrls, Has.Count.EqualTo(6),
                "Nano, Small, agent option A, the Lite and Nano agent profiles and option B; the pinned HTP folders reuse the first two repositories.");
            Assert.That(handler.Requests, Does.Contain($"api/models/{repository}/revision/{revision}"));
            Assert.That(handler.Requests, Does.Contain($"api/models/{repository}/tree/{revision}/{Folder}?recursive=true"));
            Assert.That(handler.Requests.Any(path => path.Contains("/resolve/", StringComparison.Ordinal)), Is.False);
        });
    }

    [TestCase("Mist")]
    [TestCase("Stream")]
    public async Task DownloadUsesEachPublishedCommitAndVerifiesBothHashTypesWithoutClaimingRuntimeCompatibility(string family)
    {
        using var root = new SyntheticDirectory();
        using var handler = new HubHandler();
        using var source = new HuggingFaceModelSource(new RemoteModelStorage(), handler: handler);
        var variant = (await source.ListAsync(CancellationToken.None)).Single(item => item.Family == $"KapiCoder-{family}-Mongo" && item.Variant == Folder);
        var models = Path.Combine(root.Path, "models");
        var installed = await source.DownloadAsync(variant, models, null, CancellationToken.None);

        Assert.That(installed, Is.EqualTo(Path.Combine(models, $"KapiCoder-{family}-Mongo-ONNX-{Folder}")));
        Assert.That(File.ReadAllText(Path.Combine(installed, "genai_config.json")), Is.EqualTo("hello\n"));
        Assert.That(File.ReadAllText(Path.Combine(installed, "context_qnn.bin")), Is.EqualTo("abc"));
        Assert.That(Directory.GetDirectories(models), Is.EquivalentTo(new[] { installed }));
        Assert.That(variant.RequiresUnsupportedRuntime, Is.True, "A completed download is not a runtime compatibility test.");
        Assert.That(handler.Requests.Count(path => path.Contains("/resolve/", StringComparison.Ordinal)), Is.EqualTo(2));
        Assert.That(handler.Requests, Does.Contain($"{variant.Repository}/resolve/{variant.Revision}/{Folder}/context_qnn.bin"));
        Assert.ThrowsAsync<IOException>(() => source.DownloadAsync(variant, models, null, CancellationToken.None));
    }

    [TestCase("Mist", "genai_config.json")]
    [TestCase("Mist", "context_qnn.bin")]
    [TestCase("Stream", "genai_config.json")]
    [TestCase("Stream", "context_qnn.bin")]
    public async Task CorruptGitBlobOrLfsPayloadCannotPublishEitherPinnedPackage(string family, string corruptFile)
    {
        using var root = new SyntheticDirectory();
        using var handler = new HubHandler { CorruptFile = corruptFile };
        using var source = new HuggingFaceModelSource(new RemoteModelStorage(), handler: handler);
        var variant = (await source.ListAsync(CancellationToken.None)).Single(item => item.Family == $"KapiCoder-{family}-Mongo" && item.Variant == Folder);
        var models = Path.Combine(root.Path, "models");

        var error = Assert.ThrowsAsync<InvalidDataException>(() => source.DownloadAsync(variant, models, null, CancellationToken.None));
        Assert.That(error!.Message, Does.Contain("hash"));
        Assert.That(Directory.Exists(Path.Combine(models, variant.FolderName)), Is.False);
        Assert.That(Directory.EnumerateFiles(models, "*.part", SearchOption.AllDirectories), Is.Empty);
    }

    [TestCase("Mist")]
    [TestCase("Stream")]
    public async Task ForgedRevisionCannotDownloadAPinnedFolder(string family)
    {
        using var root = new SyntheticDirectory();
        using var handler = new HubHandler();
        using var source = new HuggingFaceModelSource(new RemoteModelStorage(), handler: handler);
        var variant = (await source.ListAsync(CancellationToken.None)).Single(item => item.Family == $"KapiCoder-{family}-Mongo" && item.Variant == Folder);
        var requests = handler.Requests.Count;
        var models = Path.Combine(root.Path, "models");

        Assert.ThrowsAsync<InvalidDataException>(() => source.DownloadAsync(variant with { Revision = new string('f', 40) }, models, null, CancellationToken.None));
        Assert.That(handler.Requests, Has.Count.EqualTo(requests));
        Assert.That(Directory.Exists(models), Is.False);
    }

    [Test]
    public async Task CommitResponseMismatchDoesNotListOrFollowTheWrongRevision()
    {
        using var handler = new HubHandler { WrongNanoRevision = true };
        using var source = new HuggingFaceModelSource(new RemoteModelStorage(), handler: handler);
        var variants = await source.ListAsync(CancellationToken.None);

        Assert.That(variants.Count(item => item.Variant == Folder), Is.EqualTo(1));
        Assert.That(variants.Single(item => item.Variant == Folder).Revision, Is.EqualTo(SmallRevision));
        Assert.That(handler.Requests.Any(path => path.Contains($"/tree/{NanoRevision}/", StringComparison.Ordinal)), Is.False);
        Assert.That(variants[0].Variant, Is.EqualTo("cpu-int4"));
    }

    [Test]
    public async Task MalformedPinnedFileHashesDoNotHideTheUsableMainCatalog()
    {
        using var handler = new HubHandler { MalformedPinnedHash = true };
        using var source = new HuggingFaceModelSource(new RemoteModelStorage(), handler: handler);
        var variants = await source.ListAsync(CancellationToken.None);

        Assert.That(variants, Has.Count.EqualTo(5));
        Assert.That(variants.All(item => item.IsInstallable), Is.True);
        Assert.That(variants[0].Variant, Is.EqualTo("cpu-int4"));
    }

    [TestCase("main", Folder)]
    [TestCase(NanoRevision, "../escape")]
    public void UnsafePinnedSourceIsRejectedBeforeAnyRequest(string revision, string folder)
    {
        var repository = new RemoteModelRepository("org/model", null, []) { Revision = revision, VariantFolder = folder };
        using var handler = new HubHandler();
        Assert.Throws<ArgumentException>(() =>
        {
            using var source = new HuggingFaceModelSource(new RemoteModelStorage(), [repository], handler);
        });
        Assert.That(handler.Requests, Is.Empty);
    }

    private sealed class HubHandler : HttpMessageHandler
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
            foreach (var family in Families)
            {
                var repository = $"esilva/KapiCoder-{family}-Mongo-ONNX";
                var main = family == "Mist" ? KapiCatalog.Mist.Revision! : KapiCatalog.Stream.Revision!;
                var pinned = family == "Mist" ? NanoRevision : SmallRevision;
                if (path == $"api/models/{repository}/revision/{main}") return Json(new { sha = main, cardData = new { license = "apache-2.0" } });
                if (path == $"api/models/{repository}/revision/{pinned}")
                    return Json(new { sha = family == "Mist" && WrongNanoRevision ? main : pinned, cardData = new { license = "apache-2.0" } });
                if (path == $"api/models/{repository}/tree/{main}?recursive=true")
                {
                    var folders = LegacyFolders.Where(folder => family == "Mist" || folder != "cpu-int4").Append(Folder);
                    return Json(folders.SelectMany(folder => Files(folder, false)));
                }
                if (path == $"api/models/{repository}/tree/{pinned}/{Folder}?recursive=true")
                    return Json(Files(Folder, MalformedPinnedHash).Concat(Files("unrelated-folder", false)));
                if (path.StartsWith($"{repository}/resolve/{pinned}/{Folder}/", StringComparison.Ordinal))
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
            new { type = "file", path = folder + "/genai_config.json", size = 6, oid = BlobHash },
            new { type = "file", path = folder + "/context_qnn.bin", size = 3, oid = new string('a', 40), lfs = new { oid = malformed ? "invalid" : LfsHash } }
        ];

        private static Task<HttpResponseMessage> Json(object value) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
        { Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json") });
    }
}
