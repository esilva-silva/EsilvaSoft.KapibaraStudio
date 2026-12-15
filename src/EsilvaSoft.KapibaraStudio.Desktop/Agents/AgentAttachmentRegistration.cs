namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;

internal sealed class AgentAttachmentRegistration(Action detach) : IDisposable
{
    public void Dispose() => detach();
}
