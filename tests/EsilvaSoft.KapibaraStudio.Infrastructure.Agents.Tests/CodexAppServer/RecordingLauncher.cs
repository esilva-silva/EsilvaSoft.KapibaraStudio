using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.CodexAppServer;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.CodexAppServer;
internal sealed class RecordingLauncher : ICodexAppServerProcessLauncher
{
    public int Calls;
    public string[]? Arguments;
    public string? Home;
    public int MaxStderrBytes;
    public IAgentStdioProcess Start(string? executable, IReadOnlyList<string> arguments,
        string? workingDirectory, string codexHome, int maxStderrBytes)
    {
        Calls++;
        Arguments = arguments.ToArray();
        Home = codexHome;
        MaxStderrBytes = maxStderrBytes;
        return new MemoryStdioProcess();
    }
}
