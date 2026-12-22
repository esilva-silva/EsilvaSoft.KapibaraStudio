using System.Collections.Concurrent;
using EsilvaSoft.KapibaraStudio.Application;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>
/// Counts what the session records about tool messages and calls (never content): the invented-name corrections, the
/// envelope slips it normalized and the invalid calls it answered with an example.
/// </summary>
internal sealed class ToolFormatEvalDiagnostics : IAutocompleteDiagnostics
{
    private readonly ConcurrentQueue<string> _events = new();
    private readonly ConcurrentQueue<string> _calls = new();

    public int UnknownToolCorrections => _events.Count(item => item.StartsWith("unknown-tool", StringComparison.Ordinal));

    public int Normalizations => _calls.Where(item => item.StartsWith("normalized | ", StringComparison.Ordinal))
        .Sum(item => item["normalized | ".Length..].Split(',').Length);

    public int InvalidFormatCorrections => _calls.Count(item => item.StartsWith("invalid-format", StringComparison.Ordinal));

    public void Record(string eventName, string? detail = null, TimeSpan? duration = null)
    {
        if (detail is null) return;
        if (eventName == "agent.tool.format") _events.Enqueue(detail);
        else if (eventName == "agent.tool.call") _calls.Enqueue(detail);
    }

    public void Clear()
    {
        _events.Clear();
        _calls.Clear();
    }
}
