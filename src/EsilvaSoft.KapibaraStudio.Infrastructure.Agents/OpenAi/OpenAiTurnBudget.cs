namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;

internal sealed class OpenAiTurnBudget
{
    private int _receivedChars;

    public long Tokens { get; set; }

    public bool TryReceive(int chars, int limit)
    {
        _receivedChars += chars;
        return _receivedChars <= limit;
    }
}
