namespace EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;

internal sealed record CopilotVolatileFileEntry(string Content, DateTimeOffset Birthtime, DateTimeOffset Mtime)
{
    public int Size => System.Text.Encoding.UTF8.GetByteCount(Content);
}
