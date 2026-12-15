using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

[TestFixture]
public sealed class LocalAgentPromptCaptureTests
{
    private static LocalModelDefinition Model() => new("fixture", "fixture", Path.GetFullPath("tmp/synthetic-agent-model"), "Qwen3")
    {
        PromptFormat = LocalModelPromptFormats.Qwen3ChatMlTools,
        Capabilities = LocalModelCapabilities.Chat | LocalModelCapabilities.Agent | LocalModelCapabilities.Tools | LocalModelCapabilities.Reasoning,
        Metadata = new()
        {
            Agent = new(LocalModelPromptFormats.Qwen3ChatMlTools, "chat_template.jinja", "qwen-hermes-json", "kapibara-tools-2026-10", 12, 6144, null),
            Reasoning = new(true, "qwen3-think", 151667, 151668, true, "hard", Qwen3ChatMlFallbackRenderer.DisabledReasoningSuffix,
                new(1, 1, 128), 128, "force-close", LocalAgentPromptBuilder.ReferenceForceCloseText, "strip-previous-turns", "fixture"),
        },
    };
    private static LocalAgentProvider Provider(LocalModelDefinition model, LocalAgentPromptCaptureTestsRecordingModelService recorder) => new(recorder,
        new RecordingAutocompleteService(new() { ModelPath = model.Path, Mode = AutocompleteMode.Ai, ChatEnabled = true }));
    private static AgentTurnRequest Turn(string message) => new(AgentTurnId.New(), message, "fixture-tab", 1)
    {
        Permissions = new() { ProviderId = "local" }, Plan = new(AgentOperationMode.Planning, [], [], [], [], AgentProposalHandling.Disabled, false, AgentConfirmationCategories.None),
    };
    private static async Task<List<AgentProviderEvent>> Run(IAgentSession session, string message, CancellationToken token = default)
    {
        var events = new List<AgentProviderEvent>();
        await foreach (var item in session.RunTurnAsync(Turn(message), token)) events.Add(item);
        return events;
    }

    [Test]
    public async Task CapturesRealProviderStepsAndNextTurnHasNoPreviousReasoning()
    {
        var model = Model();
        var recorder = new LocalAgentPromptCaptureTestsRecordingModelService(model)
        {
            Chunks = index => index == 0 ? [new("<think>", 1, false) { TokenId = 151667 },
                new("TRANSIENT_CANARY", 2, false) { TokenId = 42 }] : [new("Resposta sintética.", 1, true)],
        };
        await using var session = await Provider(model, recorder).CreateSessionAsync(new("local"), CancellationToken.None);
        var first = await Run(session, "Primeiro turno");
        var second = await Run(session, "Segundo turno");
        Assert.Multiple(() =>
        {
            Assert.That(first.Any(e => e.Kind == AgentEventKind.AgentError), Is.False);
            Assert.That(second.Any(e => e.Kind == AgentEventKind.AgentError), Is.False);
            Assert.That(recorder.Captured, Has.Count.EqualTo(3));
            Assert.That(recorder.Captured[1].Messages.Any(m => m.Content.Contains("TRANSIENT_CANARY", StringComparison.Ordinal)), Is.True);
            Assert.That(recorder.Captured[1].DisableReasoning, Is.True);
            Assert.That(recorder.Captured[2].Messages.Any(m => m.Content.Contains("TRANSIENT_CANARY", StringComparison.Ordinal)), Is.False);
            Assert.That(recorder.Captured[2].Messages.Any(m => m.Content.Contains("<think>", StringComparison.Ordinal)), Is.False);
        });
        var expected = LocalAgentPromptBuilder.Build(new(null, "Segundo turno", null, [], [],
            recorder.Captured[2].Messages.Skip(1).ToArray(), true));
        Assert.That(expected.Messages, Is.EqualTo(recorder.Captured[2].Messages));
    }

    [Test]
    public async Task FailedTurnIsRemovedBeforeRecovery()
    {
        var model = Model();
        var recorder = new LocalAgentPromptCaptureTestsRecordingModelService(model)
        { BeforeStream = (index, _) => index == 0 ? Task.FromException(new InvalidOperationException("fixture")) : Task.CompletedTask };
        await using var session = await Provider(model, recorder).CreateSessionAsync(new("local"), CancellationToken.None);
        var failed = await Run(session, "FAILED_TURN_CANARY");
        var recovered = await Run(session, "Recuperação");
        Assert.That(failed.Any(e => e.Kind == AgentEventKind.AgentError), Is.True);
        Assert.That(recovered.Any(e => e.Kind == AgentEventKind.AgentError), Is.False);
        Assert.That(recorder.Captured[1].Messages.Any(m => m.Content.Contains("FAILED_TURN_CANARY", StringComparison.Ordinal)), Is.False);
    }

    [Test]
    public async Task ConcurrentTurnsAreSerializedAndCancellationDoesNotPoisonNextTurn()
    {
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var model = Model();
        var recorder = new LocalAgentPromptCaptureTestsRecordingModelService(model)
        { BeforeStream = async (index, token) => { if (index == 0) { entered.SetResult(); await Task.Delay(Timeout.Infinite, token); } } };
        await using var session = await Provider(model, recorder).CreateSessionAsync(new("local"), CancellationToken.None);
        using var cancelled = new CancellationTokenSource();
        var first = Run(session, "CANCELLED_TURN_CANARY", cancelled.Token);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var second = Run(session, "Turno concorrente");
        Assert.That(recorder.Captured, Has.Count.EqualTo(1));
        cancelled.Cancel();
        await first.WaitAsync(TimeSpan.FromSeconds(5));
        var events = await second.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.That(events.Any(e => e.Kind == AgentEventKind.AgentError), Is.False);
        Assert.That(recorder.Captured, Has.Count.EqualTo(2));
        Assert.That(recorder.Captured[1].Messages.Any(m => m.Content.Contains("CANCELLED_TURN_CANARY", StringComparison.Ordinal)), Is.False);
    }

    [Test]
    public async Task ProviderToolStepUsesSharedDescriptionAndPreservesRawAssistantAndBoundedResult()
    {
        var model = Model();
        var recorder = new LocalAgentPromptCaptureTestsRecordingModelService(model)
        { Chunks = index => index == 0 ? [new("Antes <tool_call>{\"name\":\"get_indexes\",\"arguments\":{}}</tool_call>", 1, true)]
            : [new("Resposta sintética.", 1, true)] };
        var provider = new LocalAgentProvider(recorder, new RecordingAutocompleteService(new()
        { ModelPath = model.Path, Mode = AutocompleteMode.Ai, ChatEnabled = true }), new LocalAgentPromptCaptureTestsRegistryStub());
        await using var session = await provider.CreateSessionAsync(new("local"), CancellationToken.None);
        var request = Turn("Índices sintéticos");
        request = request with { Plan = request.Plan! with { ProductTools = ["get_indexes"] } };
        await foreach (var item in session.RunTurnAsync(request, CancellationToken.None))
        {
            Assert.That(item.Kind, Is.Not.EqualTo(AgentEventKind.AgentError));
            if (item.Kind == AgentEventKind.ToolRequested)
                await session.SubmitToolResultAsync(new(default, request.TurnId, item.ToolCallId!.Value,
                    AgentToolResultStatus.Succeeded, "Fixture metadata", Truncated: true), CancellationToken.None);
        }
        Assert.That(recorder.Captured, Has.Count.EqualTo(2));
        using var tools = System.Text.Json.JsonDocument.Parse(recorder.Captured[0].ToolsJson!);
        Assert.That(tools.RootElement[0].GetProperty("function").GetProperty("description").GetString(),
            Is.EqualTo(AgentToolDescriptions.Get("get_indexes")));
        Assert.That(recorder.Captured[1].Messages.Single(m => m.Role == "assistant").Content,
            Is.EqualTo("Antes <tool_call>{\"name\":\"get_indexes\",\"arguments\":{}}</tool_call>"));
        Assert.That(recorder.Captured[1].Messages.Single(m => m.Role == "tool").Content, Does.Contain("\"truncated\":true"));
        Assert.That(recorder.Captured[1].Messages[^1].Role, Is.EqualTo("user"));
    }




}
