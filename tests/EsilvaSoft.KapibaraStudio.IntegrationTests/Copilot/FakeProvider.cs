using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.Testing;
using GitHub.Copilot;
using GitHub.Copilot.Rpc;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Copilot;

internal sealed class FakeProvider(IAgentToolRegistry registry, string root, string calls, string log) : IAgentProvider
{
    public string ProviderId => CopilotSubscriptionAgentProvider.Id;
    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken)
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        string? script = null;
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "tests", "EsilvaSoft.KapibaraStudio.IntegrationTests", "Copilot", "FakeCopilotRuntime.ps1");
            if (File.Exists(candidate)) { script = candidate; break; }
            directory = directory.Parent;
        }
        Assert.That(script, Is.Not.Null);
        var executable = OperatingSystem.IsWindows()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe") : "pwsh";
        string[] arguments = ["-NoLogo", "-NoProfile", "-NonInteractive"];
        if (OperatingSystem.IsWindows()) arguments = [.. arguments, "-ExecutionPolicy", "Bypass"];
        arguments = [.. arguments, "-File", script!, "-ContractLogPath", log, "-ScriptedToolRequestsPath", calls];
        var client = new CopilotClient(new CopilotClientOptions
        {
            Connection = RuntimeConnection.ForStdio(executable, arguments),
            UseLoggedInUser = false, Mode = CopilotClientMode.CopilotCli, BaseDirectory = root,
        });
        return Task.FromResult<IAgentSession>(new CopilotSubscriptionAgentSession(registry, options, client));
    }
}
