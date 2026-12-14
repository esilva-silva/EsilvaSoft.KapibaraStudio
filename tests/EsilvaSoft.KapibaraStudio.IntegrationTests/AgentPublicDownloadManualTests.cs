using System.Security.Cryptography;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.SystemAdapters;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

/// <summary>
/// Manual public Hub download of the local agent packages pinned in <see cref="AgentModelPublications"/>: options A and B
/// and the Nano and Lite DirectML profiles. Nano v0.2.0-preview and Lite declare short switchable reasoning.
/// </summary>
[TestFixture, NonParallelizable, Category("Integration"), Category("LocalModelIntegration")]
public sealed class AgentPublicDownloadManualTests
{
    private static readonly object[] Options =
    [
        new object[] { AgentModelPublications.Repository, AgentModelPublications.Revision, AgentModelPublications.Folder, "KapiCoder-Ocean-Classic-Mongo-ONNX-dml-fp16", true },
        new object[] { AgentModelPublications.OptionBRepository, AgentModelPublications.OptionBRevision, AgentModelPublications.OptionBFolder, "KapiCoder-Ocean-Mongo-ONNX-dml-fp16", true },
        new object[] { AgentModelPublications.NanoRepository, AgentModelPublications.NanoRevision!, AgentModelPublications.NanoFolder, AgentModelProfiles.Nano.InstallFolderName, true },
        new object[] { AgentModelPublications.LiteRepository, AgentModelPublications.LiteRevision!, AgentModelPublications.LiteFolder, AgentModelProfiles.Lite.InstallFolderName, true }
    ];

    [Explicit("Baixa pesos públicos reais (até ~8,1 GB por pacote); requer KAPI_PUBLIC_AGENT_DOWNLOAD_ROOT vazio e espaço livre."), CancelAfter(3_600_000)]
    [TestCaseSource(nameof(Options))]
    public async Task PublicAgentPackageDownloadsFromTheTagCommitAndIsRecognizedAsAnAgent(string repositoryId, string revision, string folder, string installedFolder,
        bool reasons)
    {
        var configured = Environment.GetEnvironmentVariable("KAPI_PUBLIC_AGENT_DOWNLOAD_ROOT");
        Assert.That(configured, Is.Not.Null.And.Not.Empty, "Defina KAPI_PUBLIC_AGENT_DOWNLOAD_ROOT para um diretório vazio dedicado.");
        var root = Path.Combine(Path.GetFullPath(configured!), revision);
        Assert.That(!File.Exists(root), Is.True, "O destino não pode ser um arquivo.");
        var verifyExisting = Environment.GetEnvironmentVariable("KAPI_VERIFY_EXISTING") == "1";
        if (!verifyExisting && Directory.Exists(root))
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

        var installed = verifyExisting
            ? await source.EnsureDownloadedAsync(variant, root, null, cancellationToken)
            : await source.DownloadAsync(variant, root, null, cancellationToken);

        Assert.That(installed, Is.EqualTo(Path.Combine(root, installedFolder)));
        await VerifyManifestAsync(installed);
        var catalog = new LocalModelCatalog(root, fileAccess: new LocalModelFileAccess());
        var validation = await catalog.ValidateAsync(installed);
        Assert.That(validation.Validity, Is.EqualTo(LocalModelValidity.Valid), validation.Status.Message);
        var capabilities = validation.Model!.Capabilities;
        Assert.That(capabilities.HasFlag(LocalModelCapabilities.Agent | LocalModelCapabilities.Tools), Is.True, capabilities.ToString());
        Assert.That(capabilities.HasFlag(LocalModelCapabilities.Reasoning), Is.EqualTo(reasons), capabilities.ToString());
        if (AgentModelProfiles.FindByInstallFolder(installedFolder) is { } catalogProfile)
        {
            var profile = AgentModelProfiles.ForInstalledPackage(installedFolder, validation.Model.Metadata);
            Assert.That(profile?.Id, Is.EqualTo(catalogProfile.Id), "O bloco profile do pacote publicado identifica o perfil.");
            // Nano v0.2.0-preview saiu sem measuredMemoryMiB (decisão do usuário); os picos embutidos do v2 continuam valendo.
            if (catalogProfile.Id == AgentModelProfiles.Lite.Id)
                Assert.That(validation.Model.Metadata?.AgentProfile?.MeasuredVramPeaksByContext, Is.Not.Empty, "O pacote publicado traz byContext.");
        }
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
