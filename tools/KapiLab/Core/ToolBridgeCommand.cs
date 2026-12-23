using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// <c>samples tools-bridge</c>: serves v2 tool conversations over JSONL to an external generator, one request and one answer
/// per line, until the input ends. Synthetic data only; no model, MongoDB, network or disk access.
/// </summary>
internal static class ToolBridgeCommand
{
    private const int MaximumLineChars = 4 * 1024 * 1024;
    private const int MaximumConversations = 1_000;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    internal static async Task<int> RunAsync(string profileId, CancellationToken cancellationToken = default)
    {
        // Pipes, not the console encoding: names and texts are pt-BR.
        using var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
        await using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { NewLine = "\n", AutoFlush = true };
        return await RunAsync(profileId, input, output, cancellationToken).ConfigureAwait(false);
    }

    internal static async Task<int> RunAsync(string profileId, TextReader input, TextWriter output, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        if (AgentModelProfiles.FindById(profileId) is not { } profile)
        {
            Console.Error.WriteLine("error perfil desconhecido; use um id de AgentModelProfiles, por exemplo ocean-fp16.");
            return (int)ExitCode.Usage;
        }
        var conversations = new Dictionary<string, ToolBridgeConversation>(StringComparer.Ordinal);
        while (await input.ReadLineAsync(cancellationToken).ConfigureAwait(false) is { } line)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            await output.WriteLineAsync(JsonSerializer.Serialize(Handle(line, profile, conversations), JsonOptions).AsMemory(), cancellationToken).ConfigureAwait(false);
        }
        return 0;
    }

    private static ToolBridgeResponse Handle(string line, AgentModelProfile profile, Dictionary<string, ToolBridgeConversation> conversations)
    {
        string? id = null;
        try
        {
            if (line.Length > MaximumLineChars) throw new InvalidDataException("Requisição acima do limite.");
            var request = JsonSerializer.Deserialize<ToolBridgeRequest>(line, JsonOptions) ?? throw new InvalidDataException("Requisição vazia.");
            id = request.Id;
            if (string.IsNullOrEmpty(id)) throw new InvalidDataException("Requisição sem id.");
            switch (request.Op)
            {
                case "open":
                    if (conversations.ContainsKey(id)) throw new InvalidDataException("Conversa já aberta.");
                    if (conversations.Count >= MaximumConversations) throw new InvalidDataException("Conversas demais abertas; use close.");
                    var conversation = new ToolBridgeConversation(request, profile);
                    conversations.Add(id, conversation);
                    return conversation.Opened(id);
                case "call":
                    return (conversations.GetValueOrDefault(id) ?? throw new InvalidDataException("Conversa não aberta.")).Call(request);
                case "close":
                    conversations.Remove(id);
                    return new(id);
                default:
                    throw new InvalidDataException("op aceita open, call ou close.");
            }
        }
        // One bad request must not end a generation that takes hours.
        catch (Exception exception) when (exception is InvalidDataException or JsonException or FormatException or ArgumentException or InvalidOperationException)
        {
            return new(id) { Error = exception.GetType().Name + ": " + exception.Message };
        }
    }
}
