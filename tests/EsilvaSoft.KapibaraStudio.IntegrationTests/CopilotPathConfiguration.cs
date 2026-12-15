using System.Globalization;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.UnitTests;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;
internal sealed class CopilotPathConfiguration : ICopilotCliConfiguration
{
    public string? ExecutablePath { get; set; }
    public string? ResolveExecutablePath() => ExecutablePath ?? @"C:\Users\usuario\AppData\Local\GitHubCopilotCLI\copilot.exe";
    public string? ValidateExecutablePath(string? path) => path == "invalid" ? throw new ArgumentException("Invalid") : path;
}
