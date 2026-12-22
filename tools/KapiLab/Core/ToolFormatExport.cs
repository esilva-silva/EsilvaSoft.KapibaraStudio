using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntimeGenAI;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>Tokens of one exported step: the rendered prompt and the completion with its end-of-turn token.</summary>
internal sealed record ToolFormatStepTokens(int Prompt, int Completion);

/// <summary>
/// One training sample: the exact prompt of one step of the session and what the model must write there. Only the completion
/// is a target. <c>reasoning</c> is always false: the prompt ends with the closed empty think block.
/// </summary>
internal sealed record ToolFormatExportStep(string Schema, string Id, string Example, int Step, string Split, string Task, string Tool, string Format,
    IReadOnlyList<ToolFormatDatasetMessage> Prompt, IReadOnlyList<ToolFormatDatasetMessage> Completion, JsonElement Tools, bool Reasoning)
{
    /// <summary>Null when the export ran without a tokenizer package.</summary>
    public ToolFormatStepTokens? Tokens { get; init; }
}

internal sealed record ToolFormatExportFile(string File, string Sha256, int Examples, int Steps, long? PromptTokens, long? CompletionTokens, int? MaximumStepTokens);

internal sealed record ToolFormatExportTokenizer(string Package, string TokenizerSha256, string ChatTemplateSha256, int LargestCatalogTools, int LargestCatalogTokens);

internal sealed record ToolFormatExportManifest(string Schema, string DatasetSchema, string Contract, string ToolContract, string Profile, string HeldOutDomain,
    int SkippedSteps, IReadOnlyList<ToolFormatExportFile> Files, ToolFormatExportTokenizer? Tokenizer);

/// <summary>
/// Turns the dataset into prompt/completion samples, one per model step. A whole conversation would not do: the session
/// repeats the user message at the end of every step and elides old tool results, so an earlier call was never written over
/// the conversation as it ended.
/// </summary>
internal static class ToolFormatExport
{
    internal const string StepSchema = "kapilab-tool-format-step-v1";
    internal const string ManifestSchema = "kapilab-tool-format-export-v1";

    private static readonly string[] OutputFiles = ["train.jsonl", "eval.jsonl", "manifest.json"];

    /// <summary>
    /// The steps of an example. A call that the tool refused, or a query it found wrong, and that the model then corrects is
    /// not a target (<paramref name="skipped"/> counts them): it stays in the prompt of the correction only.
    /// </summary>
    internal static IReadOnlyList<ToolFormatExportStep> Steps(ToolFormatDatasetRecord record, out int skipped)
    {
        ArgumentNullException.ThrowIfNull(record);
        var steps = new List<ToolFormatExportStep>();
        skipped = 0;
        for (var step = 0; step <= record.ToolCalls; step++)
        {
            var at = 2 + 2 * step;
            if (step + 1 < record.ToolCalls && IsMistake(record.Messages[at + 1].Content))
            {
                skipped++;
                continue;
            }
            List<ModelChatMessage> prompt = [.. record.Messages.Take(at).Select(message => new ModelChatMessage(message.Role, message.Content))];
            if (step > 0) prompt.Add(new("user", record.Messages[1].Content));
            var completion = record.Messages[step == record.ToolCalls ? record.Messages.Count - 1 : at];
            steps.Add(new(StepSchema, $"{record.Id}#{step + 1}", record.Id, step + 1, record.Split, record.Task, record.Tool, record.Format,
                [.. LocalAgentPromptBuilder.CompactToolHistory(prompt).Select(message => new ToolFormatDatasetMessage(message.Role, message.Content))],
                [completion], record.Tools, record.ReasoningEnabled));
        }
        return steps;
    }

    private static bool IsMistake(string toolMessage) =>
        toolMessage.StartsWith("{\"ok\":false", StringComparison.Ordinal) || toolMessage.StartsWith("ok: false", StringComparison.Ordinal) ||
        toolMessage.StartsWith("{\"ok\":true,\"cut\":false,\"next\":null,\"data\":{\"valid\":false", StringComparison.Ordinal);

    internal static async Task<int> RunAsync(string profileId, string? tokenizerPackage, string outputDirectory, string? workspace,
        CancellationToken cancellationToken = default)
    {
        var root = LabWorkspace.Resolve(workspace);
        if (root is null) return Usage("informe --workspace ou KAPILAB_WORKSPACE.");
        if (AgentModelProfiles.FindById(profileId) is not { } profile) return Usage("perfil desconhecido; use um id de AgentModelProfiles, por exemplo ocean-fp16.");
        // Every path is checked before the tokenizer loads.
        string Output(string file) => LabWorkspace.ResolveOutput(root, Path.Combine(outputDirectory, file));
        var paths = OutputFiles.ToDictionary(file => file, Output, StringComparer.Ordinal);
        var (domain, extra) = ToolFormatDataset.ReadDomains(root, null);
        var records = ToolFormatDataset.Generate(domain, profile, extra);
        var skipped = 0;
        var steps = records.SelectMany(record =>
        {
            var made = Steps(record, out var mistakes);
            skipped += mistakes;
            return made;
        }).ToList();
        ToolFormatExportTokenizer? tokenizer = null;
        if (tokenizerPackage is not null)
        {
            var package = Path.GetFullPath(tokenizerPackage);
            LabWorkspace.RefuseBlindInput(package, root);
            (steps, tokenizer) = Count(steps, package, cancellationToken);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(paths["manifest.json"])!);
        var files = new List<ToolFormatExportFile>();
        foreach (var split in new[] { ToolFormatDataset.TrainSplit, ToolFormatDataset.EvalSplit })
        {
            var selected = steps.Where(step => step.Split == split).ToList();
            var bytes = Encoding.UTF8.GetBytes(string.Concat(selected.Select(step => JsonSerializer.Serialize(step, ToolFormatDatasetCommand.JsonOptions) + "\n")));
            await ReplaceAsync(paths[split + ".jsonl"], bytes, cancellationToken).ConfigureAwait(false);
            files.Add(new(split + ".jsonl", Convert.ToHexStringLower(SHA256.HashData(bytes)), selected.Select(step => step.Example).Distinct().Count(), selected.Count,
                tokenizer is null ? null : selected.Sum(step => (long)step.Tokens!.Prompt),
                tokenizer is null ? null : selected.Sum(step => (long)step.Tokens!.Completion),
                tokenizer is null ? null : selected.Max(step => step.Tokens!.Prompt + step.Tokens.Completion)));
        }
        var manifest = new ToolFormatExportManifest(ManifestSchema, ToolFormatDataset.Schema, records[0].Contract, records[0].ToolContract, profile.Id,
            ToolFormatDataset.HeldOutDomain, skipped, files, tokenizer);
        // The manifest goes last: without it, the export did not finish.
        await ReplaceAsync(paths["manifest.json"], JsonSerializer.SerializeToUtf8Bytes(manifest, ToolFormatDatasetCommand.JsonOptions), cancellationToken).ConfigureAwait(false);
        Console.Error.WriteLine($"info samples.tool-formats-export profile={profile.Id} skipped={skipped} " +
            string.Join(" ", files.Select(file => $"{file.File}={file.Examples}/{file.Steps}")));
        return 0;
    }

    // The product's own chat formatter (template, tools and closed think block) with the package's tokenizer; no inference.
    private static (List<ToolFormatExportStep> Steps, ToolFormatExportTokenizer Tokenizer) Count(List<ToolFormatExportStep> steps, string package,
        CancellationToken cancellationToken)
    {
        // Loads the ONNX Runtime shipped with the KapiLab first, as the product's runtime does: GenAI alone may find the
        // older onnxruntime.dll of Windows.
        OrtEnv.Instance().DisableTelemetryEvents();
        using var config = new Config(package);
        config.ClearProviders();
        using var model = new Model(config);
        var adapter = new Qwen3ModelAdapter(new KapiLabModelFileAccess());
        var tokenizer = adapter.CreateTokenizer(model, package);
        try
        {
            var formatter = adapter.CreateChatPromptFormatter(tokenizer, package, new LocalModelMetadata
            {
                Reasoning = new(true, "qwen3-think", 151667, 151668, true, "hard", Qwen3ChatMlFallbackRenderer.DisabledReasoningSuffix,
                    null, null, null, null, null, ""),
            }) ?? throw new InvalidDataException("O pacote não tem o template de chat Qwen3.");
            int Prompt(IReadOnlyList<ToolFormatDatasetMessage> messages, string tools) => formatter.RenderTokens(new(
                [.. messages.Select(message => new ModelChatMessage(message.Role, message.Content))], tools, AddGenerationPrompt: true, DisableReasoning: true)).Count;
            var counted = steps.Select(step =>
            {
                cancellationToken.ThrowIfCancellationRequested();
                return step with { Tokens = new(Prompt(step.Prompt, step.Tools.GetRawText()), tokenizer.Encode(step.Completion[0].Content + "<|im_end|>").Count) };
            }).ToList();
            // The catalog's cost: the same first prompt with and without its tools.
            var largest = steps.MaxBy(step => step.Tools.GetRawText().Length)!;
            return (counted, new(Path.GetFileName(package), Hash(package, "tokenizer.json"), Hash(package, "chat_template.jinja"),
                largest.Tools.GetArrayLength(), Prompt(largest.Prompt, largest.Tools.GetRawText()) - Prompt(largest.Prompt, "[]")));
        }
        finally { (tokenizer as IDisposable)?.Dispose(); }
    }

    private static string Hash(string package, string file) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(package, file))));

    private static async Task ReplaceAsync(string destination, byte[] bytes, CancellationToken cancellationToken)
    {
        var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllBytesAsync(temporary, bytes, cancellationToken).ConfigureAwait(false);
            File.Move(temporary, destination, true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private static int Usage(string message)
    {
        Console.Error.WriteLine("error " + message);
        return (int)ExitCode.Usage;
    }
}
