using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using System.Text.Json;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.SystemAdapters;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;


internal sealed class PublishedKapiCoderModels : IRemoteModelSource
{
    public IReadOnlyList<Uri> RepositoryUrls { get; } = [new("https://huggingface.co/esilva/KapiCoder-Mist-Mongo"), new("https://huggingface.co/esilva/KapiCoder-Stream-Mongo")];
    public int DownloadCalls { get; private set; }

    public Task<IReadOnlyList<RemoteModelVariant>> ListAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<RemoteModelVariant>>(
    [
        Published("Nano"), Published("Small"),
        new("custom/export", new string('a', 40), "int4", "custom-int4", 100, null, new Uri("https://huggingface.co/custom/export"), [])
    ]);

    public Task<string> DownloadAsync(RemoteModelVariant variant, string modelsDirectory, IProgress<RemoteModelProgress>? progress, CancellationToken cancellationToken)
    {
        DownloadCalls++;
        throw new InvalidOperationException("Unexpected download");
    }

    private static RemoteModelVariant Published(string size)
    {
        var name = size == "Nano" ? "KapiCoder-Mist-Mongo" : "KapiCoder-Stream-Mongo";
        var url = new Uri($"https://huggingface.co/esilva/{name}");
        // Metadados públicos observados em 26/10/2026; nenhum peso é usado no teste de UI.
        var revision = size == "Nano" ? "c03bfe15ba1ff4e5b58a4b0953349eca82bb43f1" : "4ba57bc1f56a5b3cbe486dd314321ce4cdb2cae6";
        var bytes = size == "Nano" ? 988_097_824L : 3_087_467_144L;
        return new RemoteModelVariant($"esilva/{name}", revision, "safetensors", name + "-safetensors", bytes, "apache-2.0", url, [])
        { Family = name, BaseModelUrl = url, HintKey = "remoteHintRequiresOnnx", IsInstallable = false };
    }
}
