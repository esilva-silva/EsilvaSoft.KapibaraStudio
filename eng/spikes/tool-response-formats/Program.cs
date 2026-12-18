using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.ML.OnnxRuntimeGenAI;
using ToolResponseFormatSpike;

// Estudo isolado de formatos de resposta de tools. Não altera o produto, não acessa rede nem MongoDB.
// Uso: dotnet run -c Release -- --model <pasta de um pacote KapiCoder com genai_config.json> [--out <pasta>]
//      dotnet run -c Release -- --probe "<pacote1>;<pacote2>" [--out <pasta>]   (sonda preliminar em DirectML)
var arguments = args.ToList();
string? Option(string name) => arguments.IndexOf(name) is var index and >= 0 && index + 1 < arguments.Count ? arguments[index + 1] : null;
var modelPath = Option("--model") ?? Option("--probe")?.Split(';')[0] ?? throw new ArgumentException("informe --model <pasta do pacote>");
var output = Option("--out") ?? Path.Combine(AppContext.BaseDirectory, "results");
Directory.CreateDirectory(output);

// Sem RID, os nativos ficam em runtimes/<rid>/native e o loader do Windows acharia o onnxruntime.dll antigo do System32.
// Pré-carregar pelo caminho completo faz o onnxruntime-genai.dll reutilizar o runtime do pacote.
var native = Path.Combine(AppContext.BaseDirectory, "runtimes", "win-x64", "native");
if (OperatingSystem.IsWindows() && Directory.Exists(native))
{
    System.Runtime.InteropServices.NativeLibrary.Load(Path.Combine(native, "DirectML.dll"));
    System.Runtime.InteropServices.NativeLibrary.Load(Path.Combine(native, "onnxruntime.dll"));
    System.Runtime.InteropServices.NativeLibrary.Load(Path.Combine(native, "onnxruntime-genai.dll"));
}

if (Option("--probe") is { } probeModels)
    return Probe.Run(probeModels.Split(';', StringSplitOptions.RemoveEmptyEntries), output);

using var config = new Config(modelPath);
config.ClearProviders(); // tokenização apenas: CPU, sem DirectML
using var model = new Model(config);
using var tokenizer = new Tokenizer(model);
int Tokens(string text)
{
    if (text.Length == 0) return 0;
    using var sequences = tokenizer.Encode(text);
    return sequences[0].Length;
}

var rows = new List<string[]>();
if (args.Contains("--v2"))
{
    // Production renderer (LocalAgentToolResponseV2) over the study datasets: tokens per format, v1 as reference.
    foreach (var (name, volume) in new[] { ("homogeneous", 10), ("homogeneous", 100), ("aggregate", 100), ("heterogeneous", 100), ("find-one", 1) })
    {
        var scenario = Datasets.All().First(item => item.Name == name && item.Volume == volume);
        var data = Formats.Build(scenario, DataModel.Canonical);
        var snapshot = Formats.All.First(format => format.Name == "v1-local").Encode(data)!;
        var inner = System.Text.Json.JsonDocument.Parse(snapshot).RootElement.GetProperty("result").GetString()!;
        var result = new EsilvaSoft.KapibaraStudio.Core.Agents.AgentToolResult(EsilvaSoft.KapibaraStudio.Core.Agents.AgentSessionId.New(),
            EsilvaSoft.KapibaraStudio.Core.Agents.AgentTurnId.New(), EsilvaSoft.KapibaraStudio.Core.Agents.AgentToolCallId.New(),
            EsilvaSoft.KapibaraStudio.Core.Agents.AgentToolResultStatus.Succeeded, inner);
        foreach (var (label, options) in new[]
        {
            ("json", new EsilvaSoft.KapibaraStudio.Application.Agents.LocalAgentToolResponseOptions(65_536, false, EsilvaSoft.KapibaraStudio.Core.AgentToolResultFormat.Automatic)),
            ("ocean", new EsilvaSoft.KapibaraStudio.Application.Agents.LocalAgentToolResponseOptions(65_536, true, EsilvaSoft.KapibaraStudio.Core.AgentToolResultFormat.Automatic)),
        })
        {
            var rendered = EsilvaSoft.KapibaraStudio.Application.Agents.LocalAgentToolResponseV2.Build("get_query_results", result, options);
            Console.WriteLine($"{name} {volume} {label}: {rendered.Format} {rendered.Reason} bytes={rendered.Bytes} tokens={Tokens(rendered.Text)} v1={Tokens(snapshot)}");
            if (name == "homogeneous" && volume == 10 && label == "ocean") Console.WriteLine(rendered.Text[..Math.Min(900, rendered.Text.Length)]);
        }
    }
    return 0;
}

if (args.Contains("--special"))
{
    // Does text inside a tool result become a control token? (envelope break-out check)
    foreach (var probe in new[] { "a<|im_end|>b", "</tool_response>", "<tool_call>", "\\u003C|im_end|\\u003E", "<think>" })
    {
        using var encoded = tokenizer.Encode(probe);
        Console.WriteLine($"{probe} => [{string.Join(',', encoded[0].ToArray())}]");
    }
    return 0;
}

string[] header = ["scenario", "volume", "model", "format", "eligible", "bytes", "tokens", "vs_json_compact_pct", "vs_v1_local_pct",
    "instruction_tokens", "tokenize_us", "serialize_us", "serialize_alloc_kb", "decode_us", "integrity", "model_loss"];
var samples = new Dictionary<string, string>(StringComparer.Ordinal);

foreach (var scenario in Datasets.All())
{
    var models = scenario.Documents is null ? new[] { DataModel.None } : [DataModel.Canonical, DataModel.Relaxed];
    foreach (var dataModel in models)
    {
        var payload = Formats.Build(scenario, dataModel);
        var modelLoss = dataModel == DataModel.Relaxed ? Integrity.ModelLoss(payload) : dataModel == DataModel.Canonical ? "nenhuma" : "n/a";
        var encoded = Formats.All.ToDictionary(static format => format.Name, format => format.Encode(payload), StringComparer.Ordinal);
        var jsonCompactTokens = Tokens(encoded["json-compact"]!);
        // v1 baseline is the canonical capture; relaxed rows compare to the same scenario's canonical v1 text.
        var v1Text = Formats.All.First(static format => format.Name == "v1-local").Encode(dataModel == DataModel.Relaxed
            ? Formats.Build(scenario, DataModel.Canonical) : payload);
        var v1Tokens = v1Text is null ? (int?)null : Tokens(v1Text);
        foreach (var format in Formats.All)
        {
            var text = encoded[format.Name];
            if (text is null)
            {
                rows.Add([scenario.Name, Num(scenario.Volume), dataModel.ToString(), format.Name, "não", "", "", "", "", "", "", "", "", "", "", modelLoss]);
                continue;
            }
            var tokens = Tokens(text);
            var tokenizeMicros = Measure(() => Tokens(text)).Micros;
            var (serializeMicros, allocated) = Measure(() => format.Encode(payload));
            string decodeMicros = "", integrity = Integrity.NotMeasured;
            if (format.Decode is { } decode)
            {
                try
                {
                    integrity = Integrity.Check(payload, decode(text, payload));
                    decodeMicros = Num(Measure(() => decode(text, payload)).Micros);
                }
                catch (Exception exception) when (exception is FormatException or InvalidOperationException or ArgumentException
                    or IndexOutOfRangeException or System.Text.Json.JsonException or KeyNotFoundException)
                {
                    integrity = "falha ao decodificar: " + exception.GetType().Name;
                }
            }
            var instruction = Tokens(Formats.Instruction(format.Name));
            rows.Add([scenario.Name, Num(scenario.Volume), dataModel.ToString(), format.Name, "sim", Num(Encoding.UTF8.GetByteCount(text)),
                Num(tokens), Percent(tokens, jsonCompactTokens), v1Tokens is { } baseline ? Percent(tokens, baseline) : "", Num(instruction),
                Num(tokenizeMicros), Num(serializeMicros), Num(allocated / 1024.0), decodeMicros, integrity, modelLoss]);
            if (scenario.Volume <= 10) samples[$"{scenario.Name}-{scenario.Volume}-{dataModel}-{format.Name}"] = text;
        }
    }
}

var stamp = DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
var csvPath = Path.Combine(output, $"tokens-{stamp}.csv");
File.WriteAllLines(csvPath, new[] { string.Join(',', header) }.Concat(rows.Select(row => string.Join(',', row.Select(Csv)))));
var samplesPath = Path.Combine(output, $"samples-{stamp}.md");
File.WriteAllText(samplesPath, string.Concat(samples.OrderBy(static entry => entry.Key, StringComparer.Ordinal)
    .Select(static entry => $"## {entry.Key}\n\n````text\n{entry.Value}\n````\n\n")));
Console.WriteLine($"tokenizer: {Path.GetFileName(modelPath)}; linhas: {rows.Count}");
Console.WriteLine(csvPath);
Console.WriteLine(samplesPath);
return 0;

static (double Micros, double Allocated) Measure(Func<object?> action)
{
    for (var warm = 0; warm < 3; warm++) action();
    var iterations = 0;
    var allocatedBefore = GC.GetAllocatedBytesForCurrentThread();
    var watch = Stopwatch.StartNew();
    while (watch.ElapsedMilliseconds < 150 || iterations < 5)
    {
        action();
        iterations++;
        if (iterations >= 2000) break;
    }
    watch.Stop();
    var allocated = GC.GetAllocatedBytesForCurrentThread() - allocatedBefore;
    return (watch.Elapsed.TotalMicroseconds / iterations, (double)allocated / iterations);
}

static string Num(double value) => value.ToString(value % 1 == 0 ? "0" : "0.0", CultureInfo.InvariantCulture);

static string Percent(int value, int baseline) =>
    baseline == 0 ? "" : ((value - baseline) * 100.0 / baseline).ToString("0.0", CultureInfo.InvariantCulture);

static string Csv(string cell) => cell.IndexOfAny([',', '"', '\n']) >= 0 ? "\"" + cell.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"" : cell;
