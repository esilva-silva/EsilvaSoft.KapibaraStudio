using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using System.Net;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

public sealed class HuggingFaceModelSourcePortTests
{
    private const string Repository = "owner/model-ONNX";
    private const string Revision = "9e2775acb8fd226fb085bcc0668c26fa8e1be298";
    private const string BlobSha1 = "ce013625030ba8dba906f756967f9e9ca394464a";
    private const string AbcSha256 = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
    private static readonly RemoteModelRepository RepositoryConfig = new(Repository, null, [new("int4", "compacto")]);

    [Test]
    public async Task DownloadUsesOnlyStoragePortAndInstallsAfterVerifyingFiles()
    {
        var storage = new HuggingFaceModelSourcePortTestMemoryModelStorage();
        using var source = CreateSource(storage);
        var variant = (await source.ListAsync(CancellationToken.None)).Single();

        var installed = await source.DownloadAsync(variant, "/models", null, CancellationToken.None);

        Assert.That(installed, Is.EqualTo("/models/model-ONNX-int4"));
        Assert.That(storage.ReadText("/models/model-ONNX-int4/genai_config.json"), Is.EqualTo("hello\n"));
        Assert.That(storage.ReadText("/models/model-ONNX-int4/model.onnx.data"), Is.EqualTo("abc"));
        Assert.That(storage.DirectoryExists("/models/.model-ONNX-int4.download"), Is.False);
        Assert.That(storage.DirectoryExists(installed), Is.True);
        Assert.That(storage.FileOperationCount, Is.GreaterThan(0));
    }

    [Test]
    public async Task HashFailureCleansPartialFileAndRetryReusesVerifiedStagingFile()
    {
        var storage = new HuggingFaceModelSourcePortTestMemoryModelStorage();
        var handler = new HuggingFaceModelSourcePortTestHubHandler("abd", Repository, Revision, BlobSha1, AbcSha256);
        using var source = new HuggingFaceModelSource(storage, [RepositoryConfig], handler, new Uri("https://hf.test/"));
        var variant = (await source.ListAsync(CancellationToken.None)).Single();

        Assert.ThrowsAsync<InvalidDataException>(() => source.DownloadAsync(variant, "/models", null, CancellationToken.None));
        Assert.That(storage.Files.Keys, Does.Not.Contain("/models/.model-ONNX-int4.download/model.onnx.data.part"));
        Assert.That(storage.DirectoryExists("/models/model-ONNX-int4"), Is.False);

        handler.Data = "abc";
        await source.DownloadAsync(variant, "/models", null, CancellationToken.None);
        Assert.That(handler.ConfigDownloads, Is.EqualTo(1));
    }

    [Test]
    public async Task DiskQuotaFailureIsReportedBeforeAnyDownloadRequest()
    {
        var storage = new HuggingFaceModelSourcePortTestMemoryModelStorage { AvailableBytes = 0 };
        var handler = new HuggingFaceModelSourcePortTestHubHandler("abc", Repository, Revision, BlobSha1, AbcSha256);
        using var source = new HuggingFaceModelSource(storage, [RepositoryConfig], handler, new Uri("https://hf.test/"));
        var variant = (await source.ListAsync(CancellationToken.None)).Single();

        Assert.ThrowsAsync<IOException>(() => source.DownloadAsync(variant, "/models", null, CancellationToken.None));
        Assert.That(handler.FileDownloads, Is.Zero);
    }

    internal static HuggingFaceModelSource CreateSource(HuggingFaceModelSourcePortTestMemoryModelStorage storage, string content = "abc") =>
        new(storage, [RepositoryConfig], new HuggingFaceModelSourcePortTestHubHandler(content, Repository, Revision, BlobSha1, AbcSha256), new Uri("https://hf.test/"));
}
