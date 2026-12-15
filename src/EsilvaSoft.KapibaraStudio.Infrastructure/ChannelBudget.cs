namespace EsilvaSoft.KapibaraStudio.Infrastructure;

internal sealed class ChannelBudget(int tokens, long refilledAt)
{
    public double Tokens { get; set; } = tokens;
    public long RefilledAt { get; set; } = refilledAt;
    public int InFlight { get; set; }
}
