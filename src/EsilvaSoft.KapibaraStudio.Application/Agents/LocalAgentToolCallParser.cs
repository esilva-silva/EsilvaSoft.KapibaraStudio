using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

/// <summary>
/// Incremental parser for the Qwen3 Hermes JSON tool-call envelope. With <c>tolerant</c> (packages on the v2 prompt
/// contract) a few known slips are normalized instead of refused, each one listed in <see cref="Normalizations"/>: a code
/// fence around the JSON inside the envelope, <c>parameters</c> in place of <c>arguments</c>, whitespace after the
/// closing tag, text after it (shown as visible text) and further envelopes in the same step (dropped: one call per step).
/// </summary>
public sealed class LocalAgentToolCallParser(int maximumCallCharacters = 16_384, bool tolerant = false)
{
    /// <summary>Normalization of a code fence around the call JSON.</summary>
    public const string FenceNormalization = "fence";
    /// <summary>Normalization of <c>parameters</c> read as <c>arguments</c>.</summary>
    public const string ParametersNormalization = "parameters";
    /// <summary>Normalization of whitespace after the closing tag.</summary>
    public const string WhitespaceNormalization = "whitespace";
    /// <summary>Normalization of text after the closing tag, emitted as visible text.</summary>
    public const string TrailingTextNormalization = "trailing-text";
    /// <summary>Normalization of a further envelope in the same step, dropped unparsed.</summary>
    public const string ExtraCallNormalization = "extra-call";

    /// <summary>Maximum JSON nesting depth accepted inside the <c>arguments</c> object.</summary>
    public const int MaximumArgumentsJsonDepth = 8;

    private const string Open = "<tool_call>";
    private const string Close = "</tool_call>";
    private readonly StringBuilder _pending = new();
    private readonly StringBuilder _call = new();
    private readonly StringBuilder _after = new();
    private readonly List<string> _normalizations = [];
    private bool _insideCall;
    private bool _callCompleted;
    private bool _afterVisible;
    private bool _droppingExtra;
    private int _emittedCharacters;

    /// <summary>Gets the parsed tool name, or <see langword="null"/> until a complete call is parsed.</summary>
    public string? ToolName { get; private set; }
    /// <summary>Gets the raw JSON for the parsed arguments object.</summary>
    public string? ArgumentsJson { get; private set; }
    /// <summary>Gets the parse error code, if the envelope is invalid.</summary>
    public string? ErrorCode { get; private set; }
    /// <summary>Visible characters emitted before the call opened: where the call sits in the step's text.</summary>
    public int? TextBeforeCall { get; private set; }
    /// <summary>The slips normalized in this step, in the order they were met; always empty when not tolerant.</summary>
    public IReadOnlyList<string> Normalizations => _normalizations;

    /// <summary>Appends a streamed fragment and returns text outside a tool-call envelope.</summary>
    /// <param name="fragment">Next model output fragment.</param>
    /// <param name="final">Whether this is the final fragment.</param>
    /// <returns>Visible text that can be emitted to the caller.</returns>
    public string Append(string fragment, bool final = false)
    {
        var text = AppendCore(fragment, final);
        _emittedCharacters += text.Length;
        return text;
    }

    private string AppendCore(string fragment, bool final)
    {
        if (ErrorCode is not null) return "";
        _pending.Append(fragment);
        var emitted = new StringBuilder();
        while (true)
        {
            if (_insideCall)
            {
                var closeAt = _pending.ToString().IndexOf(Close, StringComparison.Ordinal);
                if (closeAt < 0)
                {
                    var pendingText = _pending.ToString();
                    var retainedMarkerPrefix = LongestMarkerPrefixSuffix(pendingText, Close);
                    var safeLength = _pending.Length - retainedMarkerPrefix;
                    if (safeLength > 0)
                    {
                        _call.Append(_pending.ToString(0, safeLength));
                        _pending.Remove(0, safeLength);
                    }
                    if (_call.Length > maximumCallCharacters) ErrorCode = "InvalidToolCallFormat";
                    if (final && ErrorCode is null) ErrorCode = "InvalidToolCallFormat";
                    break;
                }

                _call.Append(_pending.ToString(0, closeAt));
                _pending.Remove(0, closeAt + Close.Length);
                if (_call.Length > maximumCallCharacters || !ParseCall(_call.ToString()))
                {
                    ErrorCode = "InvalidToolCallFormat";
                    break;
                }

                _insideCall = false;
                _callCompleted = true;
                if (tolerant) continue;
                if (!string.IsNullOrWhiteSpace(_pending.ToString())) ErrorCode = "InvalidToolCallFormat";
                _pending.Clear();
                break;
            }

            if (_callCompleted)
            {
                if (tolerant)
                {
                    AppendAfterCall(emitted, final);
                    break;
                }
                if (!string.IsNullOrWhiteSpace(_pending.ToString())) ErrorCode = "InvalidToolCallFormat";
                _pending.Clear();
                break;
            }

            var openAt = _pending.ToString().IndexOf(Open, StringComparison.Ordinal);
            if (openAt >= 0)
            {
                emitted.Append(_pending.ToString(0, openAt));
                _pending.Remove(0, openAt + Open.Length);
                _insideCall = true;
                TextBeforeCall = _emittedCharacters + emitted.Length;
                continue;
            }

            if (final)
            {
                emitted.Append(_pending);
                _pending.Clear();
            }
            else
            {
                var pendingText = _pending.ToString();
                var retainedMarkerPrefix = LongestMarkerPrefixSuffix(pendingText, Open);
                var safeLength = _pending.Length - retainedMarkerPrefix;
                if (safeLength > 0)
                {
                    emitted.Append(_pending.ToString(0, safeLength));
                    _pending.Remove(0, safeLength);
                }
            }
            break;
        }

        return emitted.ToString();
    }

    // After the call: whitespace is held until text shows up (then it is all visible) or the step ends (then it is only
    // whitespace); a further envelope ends the visible text and everything after it is dropped.
    private void AppendAfterCall(StringBuilder emitted, bool final)
    {
        if (_droppingExtra)
        {
            _pending.Clear();
            return;
        }
        var text = _pending.ToString();
        var openAt = text.IndexOf(Open, StringComparison.Ordinal);
        var safeLength = openAt >= 0 ? openAt : text.Length - (final ? 0 : LongestMarkerPrefixSuffix(text, Open));
        var safe = text[..safeLength];
        _pending.Remove(0, openAt >= 0 ? _pending.Length : safeLength);
        if (openAt >= 0)
        {
            _droppingExtra = true;
            _normalizations.Add(ExtraCallNormalization);
        }
        if (_afterVisible) emitted.Append(safe);
        else
        {
            _after.Append(safe);
            if (!string.IsNullOrWhiteSpace(_after.ToString()))
            {
                _afterVisible = true;
                _normalizations.Add(TrailingTextNormalization);
                emitted.Append(_after);
                _after.Clear();
            }
        }
        if ((final || _droppingExtra) && !_afterVisible && _after.Length > 0)
        {
            _normalizations.Add(WhitespaceNormalization);
            _after.Clear();
        }
    }

    private static int LongestMarkerPrefixSuffix(string text, string marker)
    {
        var maximum = Math.Min(text.Length, marker.Length - 1);
        for (var length = maximum; length > 0; length--)
            if (text.AsSpan(text.Length - length).SequenceEqual(marker.AsSpan(0, length))) return length;
        return 0;
    }

    private bool ParseCall(string json)
    {
        if (tolerant && Unfenced(json) is { } unfenced)
        {
            json = unfenced;
            _normalizations.Add(FenceNormalization);
        }
        try
        {
            // The outer envelope contributes one level above the arguments object.
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = MaximumArgumentsJsonDepth + 1, CommentHandling = JsonCommentHandling.Disallow, AllowTrailingCommas = false });
            if (document.RootElement.ValueKind != JsonValueKind.Object) return false;
            string? name = null;
            JsonElement? arguments = null;
            var seenName = false;
            var seenArguments = false;
            foreach (var property in document.RootElement.EnumerateObject())
            {
                if (property.NameEquals("name") && !seenName && property.Value.ValueKind == JsonValueKind.String)
                {
                    seenName = true;
                    name = property.Value.GetString();
                }
                else if ((property.NameEquals("arguments") || tolerant && property.NameEquals("parameters")) && !seenArguments &&
                    property.Value.ValueKind == JsonValueKind.Object)
                {
                    seenArguments = true;
                    arguments = property.Value;
                    if (property.NameEquals("parameters")) _normalizations.Add(ParametersNormalization);
                }
                else return false;
            }

            if (!seenName || !seenArguments || string.IsNullOrWhiteSpace(name) || name.Length > 96 ||
                name.Any(static character => !(char.IsAsciiLetterLower(character) || char.IsAsciiDigit(character) || character == '_')))
                return false;
            ToolName = name;
            ArgumentsJson = arguments!.Value.GetRawText();
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    // ```json ... ``` (or a bare ```) around the JSON: the fence lines go, the JSON stays as written.
    private static string? Unfenced(string json)
    {
        var text = json.Trim();
        if (!text.StartsWith("```", StringComparison.Ordinal) || !text.EndsWith("```", StringComparison.Ordinal) || text.Length < 6)
            return null;
        var firstBreak = text.IndexOf('\n', StringComparison.Ordinal);
        if (firstBreak < 0) return null;
        var language = text[3..firstBreak].Trim();
        if (language.Length > 0 && !language.Equals("json", StringComparison.OrdinalIgnoreCase)) return null;
        return text[(firstBreak + 1)..^3];
    }
}
