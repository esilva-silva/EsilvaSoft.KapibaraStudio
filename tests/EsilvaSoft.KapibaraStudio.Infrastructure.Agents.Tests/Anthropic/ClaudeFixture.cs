using System.Collections.Concurrent;
using System.Net;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Tests.Anthropic;

/// <summary>Chave sintética de teste; nunca uma credencial real.</summary>
internal static class ClaudeFixture
{
    public const string SyntheticKey = "sk-ant-test-SYNTHETIC-0000000000000000";
    public static readonly SecretReference KeyReference = new(Guid.Parse("0f5d1c7e-1111-4a55-9b1e-5d2f2f0b0a01"));

    public static ClaudeAgentProviderOptions Options(ClaudeAgentBudget? budget = null) => new()
    {
        ApiKeyReference = KeyReference,
        BaseUrl = new Uri("https://claude.test.invalid"),
        Budget = budget ?? ClaudeAgentBudget.Default with
        {
            FirstEventTimeout = TimeSpan.FromSeconds(10),
            StreamIdleTimeout = TimeSpan.FromSeconds(10),
            ToolResultTimeout = TimeSpan.FromSeconds(10),
        },
    };

    public static ClaudeAgentProvider Provider(
        FakeClaudeHandler handler, ClaudeAgentProviderOptions? options = null, FakeCredentialProvider? credentials = null,
        IAgentToolRegistry? registry = null)
    {
        var configured = options ?? Options();
        return new ClaudeAgentProvider(credentials ?? new FakeCredentialProvider(), () => configured, registry, handler);
    }
}
