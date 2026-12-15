using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Infrastructure;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Testing;
using EsilvaSoft.KapibaraStudio.UnitTests;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using static EsilvaSoft.KapibaraStudio.Testing.LocalAgentScript;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

internal sealed class ObservingLocalProvider(LocalAgentProvider inner) : IAgentProvider
{
    public string ProviderId => inner.ProviderId;
    public bool IsLocal => true;
    public int SessionsStarted { get; private set; }
    public AgentProviderDescriptor Describe() => inner.Describe();
    public Task<AgentProviderStatus> GetStatusAsync(CancellationToken cancellationToken) => inner.GetStatusAsync(cancellationToken);
    public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken)
    {
        SessionsStarted++;
        return inner.CreateSessionAsync(options, cancellationToken);
    }
}
