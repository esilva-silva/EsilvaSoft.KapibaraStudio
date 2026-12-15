using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal sealed class Configuration : ICopilotCliConfiguration
{
    public string? ExecutablePath { get; set; }
    public int Validations { get; private set; }
    public string? ValidateExecutablePath(string? path) { Validations++; return path?.Trim(); }
    public string? ResolveExecutablePath() => ExecutablePath;
}
