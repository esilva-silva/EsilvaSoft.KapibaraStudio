using System.Security.Cryptography;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.SystemAdapters;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

/// <summary>Manual public Hub download of the local agent packages (options A and B) pinned in <see cref="AgentModelPublications"/>.</summary>
[TestFixture, NonParallelizable, Category("Integration"), Category("LocalModelIntegration")]
public sealed class AgentPublicDownloadManualTests
{
    private static readonly object[] Options =
    [
        new object[] { AgentModelPublications.Repository, AgentModelPublications.Revision, AgentModelPublications.Folder, "KapiCoder-Mongo-Agent-ONNX-dml-fp16" },
        new object[] { AgentModelPublications.OptionBRepository, AgentModelPublications.OptionBRevision, AgentModelPublications.OptionBFolder, "KapiCoder-Mongo-Agent-B-ONNX-dml-fp16" }
    ];

    [Explicit("Baixa cerca de 8,1 GB de pesos públicos reais; requer KAPI_PUBLIC_AGENT_DOWNLOAD_ROOT vazio e espaço livre."), CancelAfter(3_600_000)]
    [TestCaseSource(nameof(Options))]
    public async Task PublicAgentPackageDownloadsFromTheTagCommitAndIsRecognizedAsAnAgent(string repositoryId, string revision, string folder, string installedFolder)
    {
        var configured = Environment.GetEnvironmentVariable("KAPI_PUBLIC_AGENT_DOWNLOAD_ROOT");
        Assert.That(configured, Is.Not.Null.And.Not.Empty, "Defina KAPI_PUBLIC_AGENT_DOWNLOAD_ROOT para um diretório vazio dedicado.");
        var root = Path.GetFullPath(configured!);
        Assert.That(!File.Exists(root), Is.True, "O destino não pode ser um arquivo.");
        if (Directory.Exists(root))
            Assert.That(Directory.EnumerateFileSystemEntries(root), Is.Empty, "O destino deve estar vazio; nada será sobrescrito ou removido.");
        else Directory.CreateDirectory(root);

        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var repository = HuggingFaceModelSource.DefaultRepositories.Single(item => item.Repository == repositoryId);
        using var source = new HuggingFaceModelSource(new RemoteModelStorage(), [repository]);
        var variant = (await source.ListAsync(cancellationToken)).Single();
        Assert.Multiple(() =>
        {
            Assert.That(variant.Revision, Is.EqualTo(revision));
            Assert.That(variant.Variant, Is.EqualTo(folder));
            Assert.That(variant.License, Is.EqualTo("apache-2.0"));
            Assert.That(variant.IsInstallable, Is.True);
        });
        TestContext.Progress.WriteLine($"Baixando {variant.Repository}/{variant.Variant}; revisão {variant.Revision}; {variant.SizeBytes} bytes.");

        var installed = await source.DownloadAsync(variant, root, null, cancellationToken);

        Assert.That(installed, Is.EqualTo(Path.Combine(root, installedFolder)));
        await VerifyManifestAsync(installed);
        var catalog = new LocalModelCatalog(root, fileAccess: new LocalModelFileAccess());
        var validation = await catalog.ValidateAsync(installed);
        Assert.That(validation.Validity, Is.EqualTo(LocalModelValidity.Valid), validation.Status.Message);
        var capabilities = validation.Model!.Capabilities;
        Assert.That(capabilities.HasFlag(LocalModelCapabilities.Agent | LocalModelCapabilities.Tools | LocalModelCapabilities.Reasoning), Is.True, capabilities.ToString());
        TestContext.Progress.WriteLine($"Validado {installed}; capacidades {capabilities}.");
    }

    private static async Task VerifyManifestAsync(string directory)
    {
        await using var stream = File.OpenRead(Path.Combine(directory, "kapicoder_manifest.json"));
        using var manifest = await JsonDocument.ParseAsync(stream);
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var item in manifest.RootElement.GetProperty("files").EnumerateArray())
        {
            var relative = item.GetProperty("path").GetString()!;
            Assert.That(relative.Split('/').All(part => part.Length > 0 && part is not "." and not ".." && !part.Contains('\\') && !part.Contains(':')), Is.True, relative);
            Assert.That(names.Add(relative), Is.True, $"Caminho duplicado: {relative}");
            var path = Path.Combine(directory, relative.Replace('/', Path.DirectorySeparatorChar));
            Assert.That(File.Exists(path), Is.True, relative);
            Assert.That(new FileInfo(path).Length, Is.EqualTo(item.GetProperty("bytes").GetInt64()), relative);
            await using var file = File.OpenRead(path);
            var hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(file));
            Assert.That(hash, Is.EqualTo(item.GetProperty("sha256").GetString()).IgnoreCase, relative);
        }
        Assert.That(names, Is.Not.Empty);
    }
}
