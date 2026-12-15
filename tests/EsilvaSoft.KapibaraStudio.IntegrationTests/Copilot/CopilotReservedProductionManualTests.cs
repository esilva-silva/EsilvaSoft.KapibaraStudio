using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Copilot;
using EsilvaSoft.KapibaraStudio.SystemAdapters.Copilot;
using GitHub.Copilot;
using GitHub.Copilot.Rpc;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests.Copilot;

[TestFixture, Category("Integration"), Category("OfficialCli")]
internal sealed class CopilotReservedProductionManualTests
{
    [Test, Explicit("Reproduz o adapter de produção persistente/reservado com prompt e contexto sintéticos sem tools, trust ou dados do usuário.")]
    public async Task OfficialProductionAdapterStreamsReservedPersistentSessionWithSyntheticContext()
    {
        var root = Path.Combine(Path.GetTempPath(), "KapibaraStudio-CopilotReserved-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var sessionId = Guid.NewGuid().ToString("D");
        await using var store = new CopilotPersistentSessionFsStore(Path.Combine(root, "sessions"));
        var sdk = new CopilotClient(CopilotRuntimeSettings.SessionClientOptions(root,
            CopilotPersistentSessionFsStore.CreateConfiguration(root)));
        var diagnostic = new CopilotReservedProductionManualTestsDiagnosticClient(new SdkCopilotRuntimeClient(sdk));
        await using var session = new CopilotSubscriptionAgentSession(new NoTools(),
            new(CopilotSubscriptionAgentProvider.Id, "auto", root)
            {
                PersistProviderSession = true,
                ReservedProviderSessionId = sessionId,
                ConversationId = Guid.NewGuid(),
            }, diagnostic, store);
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
            var events = new List<AgentProviderEvent>();
            var request = new AgentTurnRequest(AgentTurnId.New(),
                "Responda apenas OK. Contexto sintético: {\"editor\":\"db.synthetic.find({})\"}.", "synthetic-tab", 1)
            {
                SystemPrompt = "Você é um assistente em um teste sintético. Nenhum arquivo, banco ou ferramenta deve ser acessado.",
                Plan = new(AgentOperationMode.Agent, [], [], [], [], AgentProposalHandling.Disabled,
                    false, AgentConfirmationCategories.None),
            };
            await foreach (var item in session.RunTurnAsync(request, timeout.Token)) events.Add(item);
            TestContext.Progress.WriteLine($"Última fase RPC: {diagnostic.Stage}; exceção: {diagnostic.Failure?.GetType().Name ?? "none"}; HResult: {diagnostic.Failure?.HResult ?? 0}; causa: {FailureCategory(diagnostic.Failure)}.");
            Assert.That(events.Where(item => item.Kind == AgentEventKind.AgentError).Select(item => item.Text), Is.Empty,
                $"Fase {diagnostic.Stage}; exceção {diagnostic.Failure?.GetType().Name}; causa {FailureCategory(diagnostic.Failure)}.");
            Assert.That(events.Any(item => item.Kind == AgentEventKind.MessageDelta && !string.IsNullOrWhiteSpace(item.Text)), Is.True);
        }
        finally
        {
            await session.DisposeAsync();
            await store.DeleteSessionAsync(sessionId, CancellationToken.None);
            await store.DisposeAsync();
            if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
        }
    }

    private static string FailureCategory(Exception? failure)
    {
        if (failure is null) return "none";
        var message = failure.Message;
        foreach (var category in new[] { "permission", "trust", "hook", "session", "model", "agent", "sqlite", "access", "protocol", "method", "authentication" })
            if (message.Contains(category, StringComparison.OrdinalIgnoreCase)) return category;
        return "unclassified";
    }
}
