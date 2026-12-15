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


internal sealed class ControlledRemoteModels : IRemoteModelSource
{
    public static readonly string[] Titles =
    [
        "SlopCoder-Mongo-0.5B — CPU INT4", "SlopCoder-Mongo-0.5B — GPU DirectML FP16",
        "SlopCoder-Mongo-1.5B-full — CPU INT8", "SlopCoder-Mongo-1.5B-full — GPU DirectML FP16"
    ];

    public IReadOnlyList<Uri> RepositoryUrls { get; } =
        [new("https://huggingface.co/esilva/SlopCoder-Mongo-0.5B-ONNX"), new("https://huggingface.co/esilva/SlopCoder-Mongo-1.5B-full-ONNX")];

    public TaskCompletionSource Gate { get; set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<IReadOnlyList<RemoteModelVariant>> ListAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RemoteModelVariant>>(
        [
            Variant("0.5B", "int4", 415_000_000, "padrão em CPU: menor e mais rápido"),
            Variant("0.5B", "dml-fp16", 1_010_000_000, "padrão com GPU: melhor qualidade e menor latência"),
            Variant("1.5B-full", "int8", 2_700_000_000, "recomendado em CPU"),
            Variant("1.5B-full", "dml-fp16", 3_120_000_000, "recomendado com GPU")
        ]);

    public async Task<string> DownloadAsync(RemoteModelVariant variant, string modelsDirectory, IProgress<RemoteModelProgress>? progress, CancellationToken cancellationToken)
    {
        progress?.Report(new RemoteModelProgress(variant.SizeBytes / 2, variant.SizeBytes, "model.onnx.data"));
        await Gate.Task.WaitAsync(cancellationToken);
        // A structurally valid Qwen FIM export, so the catalog lists the installed folder.
        var path = Path.Combine(modelsDirectory, variant.FolderName);
        Directory.CreateDirectory(path);
        File.WriteAllText(Path.Combine(path, "genai_config.json"), """{"model":{"type":"qwen2","decoder":{"filename":"model.onnx"}}}""");
        File.WriteAllText(Path.Combine(path, "model.onnx"), "onnx");
        File.WriteAllText(Path.Combine(path, "tokenizer.json"), JsonSerializer.Serialize(new { added_tokens = QwenFimPromptBuilder.SpecialTokens.Select(token => new { content = token }) }));
        File.WriteAllText(Path.Combine(path, "tokenizer_config.json"), "{}");
        return path;
    }

    private static RemoteModelVariant Variant(string size, string folder, long bytes, string hint)
    {
        var repository = $"esilva/SlopCoder-Mongo-{size}-ONNX";
        return new RemoteModelVariant(repository, new string('a', 40), folder, $"SlopCoder-Mongo-{size}-ONNX-{folder}", bytes, "deepseek-license",
            new Uri($"https://huggingface.co/{repository}/tree/main/{folder}"), [])
        {
            Family = $"SlopCoder-Mongo-{size}", Hint = hint, BaseModelUrl = new Uri($"https://huggingface.co/esilva/SlopCoder-Mongo-{size}")
        };
    }
}
