namespace EsilvaSoft.KapibaraStudio.Core.Agents;

public readonly record struct AgentApprovalId(string Value)
{
    public static AgentApprovalId New() => new(Guid.NewGuid().ToString("N"));

    public bool IsValid => Guid.TryParseExact(Value, "N", out _);
}
