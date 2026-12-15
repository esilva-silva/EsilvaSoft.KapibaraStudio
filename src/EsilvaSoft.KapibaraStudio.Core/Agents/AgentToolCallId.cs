namespace EsilvaSoft.KapibaraStudio.Core.Agents;

public readonly record struct AgentToolCallId(string Value)
{
    public static AgentToolCallId New() => new(Guid.NewGuid().ToString("N"));

    public bool IsValid => Guid.TryParseExact(Value, "N", out _);
}
