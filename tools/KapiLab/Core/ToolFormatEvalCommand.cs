using System.Globalization;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record ToolFormatEvalReport(string Schema, string Package, string Model, string Contract, string Profile, string? Provider,
    string? Backend, string Thinking, int? Seed, string DomainSha256, ToolFormatEvalSummary Summary,
    IReadOnlyList<ToolFormatEvalCaseResult> Cases, string IdeCommit, string GenAi);

/// <summary>
/// <c>agent formats</c>: evaluates a real local Qwen3 agent package on the v2 tool-format dataset (<see cref="ToolFormatEval"/>).
/// Manual measurement, never part of CI: it loads the model, but reads no MongoDB, grant or user data, and writes only the report.
/// </summary>
internal static class ToolFormatEvalCommand
{
    internal const int DefaultCaseTimeoutSeconds = 180;

    /// <summary>Resolves <c>--contract</c>: <c>package</c> follows what the package declares; <c>v1</c>/<c>v2</c> pin it.</summary>
    internal static bool TryContract(string contract, LocalModelDefinition model, out bool toolResultsV2)
    {
        var v2 = AgentPromptFamilies.Qwen3.ToolResultsV2ContractId;
        toolResultsV2 = contract switch
        {
            "v2" => true,
            "v1" => false,
            _ => string.Equals(model.Metadata?.AgentContract, v2, StringComparison.Ordinal),
        };
        return contract is "package" or "v1" or "v2";
    }

    internal static async Task<int> RunAsync(string package, string profileId, string contract, string? domainPath, string? task,
        string? variant, string? split, int? limit, int? seed, string? thinking, string device, bool viaQueue, bool standaloneGpu, int? contextTokens,
        int? caseTimeoutSeconds, bool resume, string? output, string? workspace, CancellationToken cancellationToken = default)
    {
        var root = LabWorkspace.Resolve(workspace);
        if (root is null) return Usage("informe --workspace ou KAPILAB_WORKSPACE para selecionar o laboratório.");
        if (AgentModelProfiles.FindById(profileId) is not { } profile) return Usage("perfil desconhecido; use um id de AgentModelProfiles, por exemplo ocean-fp16.");
        if (contract is not ("package" or "v1" or "v2")) return Usage("--contract aceita package, v1 ou v2.");
        if (variant is not (null or "all" or "automatic" or "paired")) return Usage("--variant aceita all, automatic ou paired.");
        if (split is not (null or "all" or ToolFormatDataset.TrainSplit or ToolFormatDataset.EvalSplit)) return Usage("--split aceita all, train ou eval.");
        if (limit is < 1 or > 1000) return Usage("--limit deve estar entre 1 e 1000.");
        if (caseTimeoutSeconds is < 10 or > 3600) return Usage("--case-timeout deve estar entre 10 e 3600 segundos.");
        bool? reasoning;
        switch (thinking ?? "default")
        {
            case "default": reasoning = null; break;
            case "on": reasoning = true; break;
            case "off": reasoning = false; break;
            default: return Usage("--thinking aceita apenas default, on ou off.");
        }
        if (!ModelRunCommand.TryParseDeviceOption(device, out var acceleration)) return Usage("--device aceita apenas auto, cpu, gpu ou npu.");
        if (!GpuExecutionCoordination.TryParseMode(viaQueue, standaloneGpu, out var gpuMode)) return Usage("escolha apenas um modo GPU.");

        var outputPath = output is null ? null : LabWorkspace.ResolveOutput(root, output);
        if (resume && outputPath is null) return Usage("--resume exige --out: os casos já medidos vêm de <out>.cases.jsonl.");
        var packagePath = Path.GetFullPath(package);
        LabWorkspace.RefuseBlindInput(packagePath, root);
        var fileAccess = new KapiLabModelFileAccess();
        var catalog = new LocalModelCatalog(Path.GetDirectoryName(packagePath), fileAccess: fileAccess);
        var validation = await catalog.ValidateAsync(packagePath, cancellationToken).ConfigureAwait(false);
        if (validation.Status.State != LocalModelState.Available || validation.Model is not { } model ||
            !model.Capabilities.HasFlag(LocalModelCapabilities.Agent) || !model.Capabilities.HasFlag(LocalModelCapabilities.Tools) ||
            AgentPromptFamilies.ForPromptFormat(model.PromptFormat) is null || model.Metadata?.Agent is null)
        {
            Console.Error.WriteLine("error pacote sem agente Qwen3 (capabilities agent/tools, bloco agent, qwen3-chatml-tools-v1).");
            return (int)ExitCode.PackageInvalid;
        }
        TryContract(contract, model, out var toolResultsV2);

        var domainRelative = domainPath ?? ToolFormatDataset.DefaultDomain;
        var (domain, extra) = ToolFormatDataset.ReadDomains(root, domainPath);
        if (outputPath is not null) LabWorkspace.RefuseInputOverwrite(root, outputPath, [ReadArtifactPath(domainRelative, root)]);
        var cases = ToolFormatEval.Select(ToolFormatDataset.Cases(domain, profile, extra), toolResultsV2, task, variant, limit, split);
        if (cases.Count == 0) return Usage("nenhum caso do dataset corresponde aos filtros.");

        var settings = new AutocompleteSettings
        {
            ModelPath = packagePath,
            Acceleration = acceleration,
            ChatEnabled = true,
            ContextTokens = ModelRunChatCommand.ResolveContextTokens(model, contextTokens),
            AiTimeoutMilliseconds = 60_000,
        }.Validate();
        var timeout = TimeSpan.FromSeconds(caseTimeoutSeconds ?? DefaultCaseTimeoutSeconds);
        var diagnostics = new ToolFormatEval.FormatDiagnostics();
        var evalSettings = new ToolFormatEval.ToolFormatEvalSettings(settings);
        // Each finished case is appended to <out>.cases.jsonl, so a run that is stopped keeps what it measured.
        var progressPath = outputPath is null ? null : outputPath + ".cases.jsonl";
        var results = new List<ToolFormatEvalCaseResult>();
        if (resume && File.Exists(progressPath))
            results.AddRange((await File.ReadAllLinesAsync(progressPath!, cancellationToken).ConfigureAwait(false)).Where(line => line.Length > 0)
                .Select(line => JsonSerializer.Deserialize<ToolFormatEvalCaseResult>(line, ToolFormatDatasetCommand.JsonOptions)!));
        var total = cases.Count;
        cases = ToolFormatEval.Pending(cases, results);
        if (cases.Count == 0) return Usage("todos os casos já foram medidos em " + Path.GetFileName(progressPath) + ".");
        string? provider;
        string? backend;
        try
        {
            await using var models = KapiLabModelServices.Create(catalog, fileAccess, "agent-formats", root, gpuMode);
            var local = ToolFormatEval.Provider(models, evalSettings, toolResultsV2, profile, diagnostics);
            var availability = await local.GetAvailabilityAsync(cancellationToken).ConfigureAwait(false);
            if (!availability.IsAvailable || !availability.Capabilities.ToolCalling)
            {
                Console.Error.WriteLine($"error agente local indisponível para o pacote: {availability.Reason}.");
                return (int)ExitCode.PackageInvalid;
            }
            if (progressPath is not null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(progressPath)!);
                if (!resume) File.Delete(progressPath);
            }
            await models.LoadModelAsync(LocalModelRole.Chat, settings, cancellationToken).ConfigureAwait(false);
            foreach (var (item, index) in cases.Select((item, index) => (item, index)))
            {
                var result = await ToolFormatEval.RunCaseAsync(local, evalSettings, diagnostics, item, toolResultsV2, profile, seed, reasoning,
                    timeout, cancellationToken).ConfigureAwait(false);
                results.Add(result);
                // The ONNX/DirectML runtime keeps memory between generations of different lengths: in the first full round of
                // Ocean 1.2 the process grew 2.5-5 GB per case up to 48 GB, and the cases slowed down until they timed out.
                // Reloading the model between cases keeps every case on the same footing; the load is not part of DurationMs.
                await models.UnloadModelAsync(cancellationToken).ConfigureAwait(false);
                if (index + 1 < cases.Count) await models.LoadModelAsync(LocalModelRole.Chat, settings, cancellationToken).ConfigureAwait(false);
                if (progressPath is not null)
                    await File.AppendAllTextAsync(progressPath, JsonSerializer.Serialize(result, ToolFormatDatasetCommand.JsonOptions) + "\n",
                        cancellationToken).ConfigureAwait(false);
                Console.Error.WriteLine($"info agent.formats {results.Count}/{total} case={result.Id} passed={result.Passed} " +
                    $"tools={result.ToolCalls.Count}/{result.ReferenceToolCalls} error={result.ErrorCode ?? "-"} " +
                    $"ms={result.DurationMs.ToString("0", CultureInfo.InvariantCulture)}");
            }
            (provider, backend) = (models.Status.Provider, models.Status.Backend?.ToString());
        }
        catch (LocalModelUnavailableException exception) when (KapiLabModelServices.IsGpuLockUnavailable(exception))
        {
            Console.Error.WriteLine("error outra execução do KapiLab mantém o lock de carga GPU.");
            return (int)ExitCode.GpuBusy;
        }

        var summary = ToolFormatEval.Summarize(results);
        var environment = EnvironmentReport.Create();
        var report = new ToolFormatEvalReport(ToolFormatEval.ReportSchema, Path.GetFileName(packagePath), model.Name,
            toolResultsV2 ? AgentPromptFamilies.Qwen3.ToolResultsV2ContractId! : LocalAgentPromptBuilder.ContractId, profile.Id, provider, backend,
            thinking ?? "default", seed, KapiSimFixture.Hash(JsonSerializer.Serialize(domain, KapiSimFixture.JsonOptions)), summary, results,
            environment.IdeCommit ?? "", environment.GenAiVersion);
        await WriteAsync(report, outputPath, "agent.formats", cancellationToken).ConfigureAwait(false);
        // A measurement, not a gate: the thresholds of the bake-off are fixed before the round, outside the KapiLab.
        return (int)ExitCode.Success;
    }

    /// <summary>
    /// <c>agent formats-rescore</c>: scores the answers of an existing report again with the current dataset's expected values,
    /// without loading any model. Turns that ended in error stay failed; only the answer check changes.
    /// </summary>
    internal static async Task<int> RescoreAsync(string input, string? domainPath, string? output, string? workspace,
        CancellationToken cancellationToken = default)
    {
        var root = LabWorkspace.Resolve(workspace);
        if (root is null) return Usage("informe --workspace ou KAPILAB_WORKSPACE para selecionar o laboratório.");
        var inputPath = ReadArtifactPath(input, root);
        ToolFormatEvalReport? previous;
        try
        {
            previous = JsonSerializer.Deserialize<ToolFormatEvalReport>(await File.ReadAllTextAsync(inputPath, cancellationToken).ConfigureAwait(false),
                ToolFormatDatasetCommand.JsonOptions);
        }
        catch (JsonException)
        {
            previous = null;
        }
        if (previous is null || previous.Schema != ToolFormatEval.ReportSchema) return Usage("--in não é um relatório " + ToolFormatEval.ReportSchema + ".");
        if (AgentModelProfiles.FindById(previous.Profile) is not { } profile) return Usage("o relatório cita um perfil desconhecido.");
        var outputPath = output is null ? null : LabWorkspace.ResolveOutput(root, output);
        var domainRelative = domainPath ?? ToolFormatDataset.DefaultDomain;
        var (domain, extra) = ToolFormatDataset.ReadDomains(root, domainPath);
        if (outputPath is not null) LabWorkspace.RefuseInputOverwrite(root, outputPath, [inputPath, ReadArtifactPath(domainRelative, root)]);
        var domainHash = KapiSimFixture.Hash(JsonSerializer.Serialize(domain, KapiSimFixture.JsonOptions));
        if (domainHash != previous.DomainSha256) Console.Error.WriteLine("warning o domínio mudou desde a rodada; os casos são casados pelo id.");
        var expected = ToolFormatDataset.Cases(domain, profile, extra).ToDictionary(item => item.Record.Id, item => item.Record.Expected, StringComparer.Ordinal);
        var changed = 0;
        var results = previous.Cases.Select(result =>
        {
            if (!expected.TryGetValue(result.Id, out var current))
            {
                Console.Error.WriteLine($"warning caso {result.Id} não existe mais no dataset; pontuação mantida.");
                return result;
            }
            var matched = result.ErrorCode is null && ToolFormatEval.Matches(current, result.Answer);
            if (matched != result.Passed) changed++;
            return result with { Expected = current, Passed = matched, AnswerMatched = matched };
        }).ToList();
        var report = previous with { Summary = ToolFormatEval.Summarize(results), Cases = results, DomainSha256 = domainHash };
        Console.Error.WriteLine($"info agent.formats-rescore before={previous.Summary.Passed}/{previous.Summary.Cases} changed={changed}");
        await WriteAsync(report, outputPath, "agent.formats-rescore", cancellationToken).ConfigureAwait(false);
        return (int)ExitCode.Success;
    }

    private static async Task WriteAsync(ToolFormatEvalReport report, string? outputPath, string command, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(report, ToolFormatDatasetCommand.JsonOptions);
        if (outputPath is null) await Console.Out.WriteLineAsync(json).ConfigureAwait(false);
        else
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
            var temporary = outputPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try { await File.WriteAllTextAsync(temporary, json, cancellationToken).ConfigureAwait(false); File.Move(temporary, outputPath, overwrite: true); }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
        var summary = report.Summary;
        Console.Error.WriteLine($"info {command} contract={report.Contract} cases={summary.Cases} passed={summary.Passed} " +
            $"rate={summary.PassRate.ToString("0.0000", CultureInfo.InvariantCulture)} " +
            string.Join(" ", summary.ByFormat.Select(entry => $"{entry.Key}={entry.Value.Passed}/{entry.Value.Cases}")) +
            $" normalized={summary.Normalizations} invalid-format={summary.InvalidFormatCorrections}");
    }

    private static string ReadArtifactPath(string path, string root) => KapiLabCommandLine.ReadArtifactPath(path, root);

    private static int Usage(string message)
    {
        Console.Error.WriteLine("error " + message);
        return (int)ExitCode.Usage;
    }
}
