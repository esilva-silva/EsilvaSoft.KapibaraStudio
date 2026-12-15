using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Copilot;

internal sealed class Configuration(string? path, Func<string?> resolve) : ICopilotCliConfiguration
{
    public string? ExecutablePath { get; set; } = path;
    public string? ResolveExecutablePath() => resolve();
    public string? ValidateExecutablePath(string? value) => value;
}
