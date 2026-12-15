using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using System.Net;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, Category("Integration")]
public sealed class HuggingFaceModelSourceTests
{
    internal const string Repository = "esilva/SlopCoder-Mongo-0.5B-ONNX";
    internal const string Revision = "9e2775acb8fd226fb085bcc0668c26fa8e1be298";
    // Independent reference vectors: git blob id of "hello\n" and SHA-256 of "abc".
    internal const string HelloBlobSha1 = "ce013625030ba8dba906f756967f9e9ca394464a";
    internal const string AbcSha256 = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
    internal static readonly RemoteModelRepository Configured = new(Repository, "esilva/SlopCoder-Mongo-0.5B", [new("int8", "qualidade maior")]);

    [Test]
    public async Task ListNamesVariantsByFamilyHardwareAndPrecisionInPublisherOrder()
    {
        using var fixture = new HuggingFaceModelSourceTestsHubFixture();
        using var source = fixture.Source();
        var variants = await source.ListAsync(CancellationToken.None);
        Assert.That(string.Join(",", variants.Select(variant => variant.Variant)), Is.EqualTo("int8,int4"),
            "Configured folders come first; root files and folders without genai_config.json are not models.");
        var int8 = variants[0];
        var int4 = variants[1];
        Assert.That(int8.Title, Is.EqualTo("SlopCoder-Mongo-0.5B — CPU INT8"), "The family comes from the transformers repository, not the export repository.");
        Assert.That(int8.Hint, Is.EqualTo("qualidade maior"));
        Assert.That(int4.Hint, Is.Null);
        Assert.That(int4.BaseModelUrl, Is.EqualTo(new Uri("https://hf.test/esilva/SlopCoder-Mongo-0.5B")));
        Assert.That(int4.FolderName, Is.EqualTo("SlopCoder-Mongo-0.5B-ONNX-int4"));
        Assert.That(int4.Revision, Is.EqualTo(Revision));
        Assert.That(int4.License, Is.EqualTo("deepseek-license"));
        Assert.That(int4.SizeBytes, Is.EqualTo(9));
        Assert.That(string.Join(",", int4.Files.Select(file => file.Path)), Is.EqualTo("int4/genai_config.json,int4/model.onnx.data"), "The escaping path is skipped.");
        Assert.That(int4.Files[1].Sha256, Is.EqualTo(AbcSha256));
    }

    [Test]
    public async Task UnreachableRepositoryDoesNotHideOthersAndUnconfiguredRepositoryIsRejected()
    {
        using var fixture = new HuggingFaceModelSourceTestsHubFixture();
        using var partial = fixture.Source(Configured, new RemoteModelRepository("esilva/Missing-ONNX", null, []));
        var variants = await partial.ListAsync(CancellationToken.None);
        Assert.That(variants, Has.Count.EqualTo(2));
        using var missing = fixture.Source(new RemoteModelRepository("esilva/Missing-ONNX", null, []));
        Assert.ThrowsAsync<HttpRequestException>(() => missing.ListAsync(CancellationToken.None), "Nothing listed at all is reported.");
        var foreign = variants[0] with { Repository = "esilva/Other-ONNX" };
        Assert.ThrowsAsync<InvalidDataException>(() => partial.DownloadAsync(foreign, fixture.Models, null, CancellationToken.None));
    }

    [Test]
    public async Task DownloadVerifiesEveryFileAndInstallsACatalogFolderWithoutOverwriting()
    {
        using var fixture = new HuggingFaceModelSourceTestsHubFixture();
        using var source = fixture.Source();
        var variant = (await source.ListAsync(CancellationToken.None)).Single(item => item.Variant == "int4");
        var reports = new List<RemoteModelProgress>();
        var path = await source.DownloadAsync(variant, fixture.Models, new SynchronousProgress(reports.Add), CancellationToken.None);
        Assert.That(path, Is.EqualTo(Path.Combine(fixture.Models, "SlopCoder-Mongo-0.5B-ONNX-int4")));
        Assert.That(File.ReadAllText(Path.Combine(path, "genai_config.json")), Is.EqualTo("hello\n"));
        Assert.That(File.ReadAllText(Path.Combine(path, "model.onnx.data")), Is.EqualTo("abc"));
        Assert.That(Directory.GetDirectories(fixture.Models), Is.EqualTo(new[] { path }), "No staging folder is left behind.");
        Assert.That(reports[^1].CompletedBytes, Is.EqualTo(variant.SizeBytes));
        Assert.ThrowsAsync<IOException>(() => source.DownloadAsync(variant, fixture.Models, null, CancellationToken.None), "An installed model is never overwritten.");
    }

    [Test]
    public async Task CorruptFileInstallsNothingAndRetryResumesFromVerifiedFiles()
    {
        using var fixture = new HuggingFaceModelSourceTestsHubFixture();
        fixture.Content["int4/model.onnx.data"] = "abd";
        using var source = fixture.Source();
        var variant = (await source.ListAsync(CancellationToken.None)).Single(item => item.Variant == "int4");
        var target = Path.Combine(fixture.Models, variant.FolderName);
        Assert.ThrowsAsync<InvalidDataException>(() => source.DownloadAsync(variant, fixture.Models, null, CancellationToken.None));
        Assert.That(Directory.Exists(target), Is.False);
        Assert.That(Directory.GetFiles(fixture.Models, "*.part", SearchOption.AllDirectories), Is.Empty);

        fixture.Content["int4/model.onnx.data"] = "abc";
        await source.DownloadAsync(variant, fixture.Models, null, CancellationToken.None);
        Assert.That(fixture.Requests["int4/genai_config.json"], Is.EqualTo(1), "A file verified in the failed attempt is not downloaded again.");
        Assert.That(File.ReadAllText(Path.Combine(target, "model.onnx.data")), Is.EqualTo("abc"));
    }

    [Test]
    public async Task CancelledDownloadLeavesNoInstalledFolder()
    {
        using var fixture = new HuggingFaceModelSourceTestsHubFixture();
        using var source = fixture.Source();
        var variant = (await source.ListAsync(CancellationToken.None)).Single(item => item.Variant == "int8");
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        Assert.CatchAsync<OperationCanceledException>(() => source.DownloadAsync(variant, fixture.Models, null, cancelled.Token));
        Assert.That(Directory.Exists(Path.Combine(fixture.Models, variant.FolderName)), Is.False);
        Assert.That(await new LocalModelCatalog(fixture.Models, fileAccess: new LocalModelFileAccess()).DiscoverAsync(), Is.Empty, "The staging folder is hidden from the catalog.");
    }
}
