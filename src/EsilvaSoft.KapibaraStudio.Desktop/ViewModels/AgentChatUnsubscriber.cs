namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed class AgentChatUnsubscriber(Action dispose) : IDisposable
{
    public void Dispose() => dispose();
}
