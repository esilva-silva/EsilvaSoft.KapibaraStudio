using System.CommandLine;
using System.Runtime.CompilerServices;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using NUnit.Framework;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

[TestFixture]
public sealed class AgentBenchCommandTests
{
    private static readonly int?[] ExpectedSeeds = [0, 1, 2, 3, 4, 5];
    private static readonly int[] MeasuredIterations = [1, 2, 3, 4, 5];

    [Test]
    public void BenchParsesItsOwnOptionsAlongsideTheSharedAgentOptions()
    {
        var root = KapiLabCommandLine.Build();
        var parsed = root.Parse(["agent", "bench", "--package", "fake", "--in", "fake.json", "--allow-benchmark",
            "--warmup", "2", "--iterations", "5", "--seeds", "7,11", "--session-mode", "--device", "cpu"]);
        var command = parsed.CommandResult.Command;
        T Value<T>(string name) => parsed.GetValue((Option<T>)command.Options.Single(option => option.Name.TrimStart('-') == name))!;
        Assert.Multiple(() =>
        {
            Assert.That(parsed.Errors, Is.Empty);
            Assert.That(command.Name, Is.EqualTo("bench"));
            Assert.That(Value<bool>("allow-benchmark"), Is.True);
            Assert.That(Value<int>("warmup"), Is.EqualTo(2));
            Assert.That(Value<int>("iterations"), Is.EqualTo(5));
            Assert.That(Value<string>("seeds"), Is.EqualTo("7,11"));
            Assert.That(Value<bool>("session-mode"), Is.True);
            Assert.That(Value<string>("device"), Is.EqualTo("cpu"));
        });
        Assert.That(root.Parse(["agent", "run", "--package", "fake", "--in", "fake.json", "--warmup", "2"]).Errors, Is.Not.Empty);
    }

    [TestCase(false, false, 1, 3, "--allow-benchmark")]
    [TestCase(true, true, 1, 3, "fora do CI")]
    [TestCase(true, false, -1, 3, "--warmup")]
    [TestCase(true, false, 11, 3, "--warmup")]
    [TestCase(true, false, 1, 0, "--iterations")]
    [TestCase(true, false, 1, 21, "--iterations")]
    public void InvalidBenchmarkOptionsAreRefusedBeforeLoadingAnything(bool allowed, bool ci, int warmup, int iterations, string reason)
    {
        Assert.That(AgentBenchCommand.TryOptions(allowed, ci, warmup, iterations, out var settings, out var error), Is.False);
        Assert.That(settings, Is.Null);
        Assert.That(error, Does.Contain(reason));
    }

    [Test]
    public async Task MeasuredTurnsDiscardWarmupAndKeepOnlyHashesAndTypedMetrics()
    {
        Assert.That(AgentBenchCommand.TryOptions(true, false, 1, 5, out var options, out var error), Is.True, error);
        const string prompt = "prompt-canary-never-export";
        const string reasoning = "reasoning-canary-never-export";
        const string answer = "answer-canary-never-export";
        var provider = new FakeProvider(seed => seed switch
        {
            3 => [Rejected(LocalToolCallRejection.InvalidEnvelope)],
            4 => [Rejected(LocalToolCallRejection.OutsideTurnPlan)],
            5 => [Rejected(LocalToolCallRejection.CallLimit)],
            _ => Answer(reasoning, answer, truncated: seed == 1),
        });
        await using var runtime = new AgentRuntime([provider]);
        var samples = new List<AgentBenchCommand.Sample>();
        foreach (var repetition in AgentBenchCommand.Repetitions(options))
        {
            var capture = AgentBenchCommand.StartTurn(options, repetition);
            var session = await runtime.StartSessionAsync(new(LocalAgentProvider.Id), CancellationToken.None);
            var request = new AgentTurnRequest(AgentTurnId.New(), prompt, "bench-tab", 1) { SamplingSeed = repetition.Number };
            var elapsed = repetition.Number switch { 0 => 9999, 1 => 10, _ => 30 };
            var outcome = AgentTurnOutcome.OutcomeUnknown;
            await foreach (var item in runtime.RunTurnAsync(session, request))
            {
                capture?.Observe(item, elapsed);
                if (item.Kind == AgentEventKind.TaskCompleted) outcome = item.Outcome!.Value;
            }
            await runtime.CloseSessionAsync(session, CancellationToken.None);
            if (capture is not null)
                samples.Add(capture.Finish(repetition.Number, KapiSimFixture.Hash(prompt), outcome == AgentTurnOutcome.Completed ? answer : "",
                    repetition.Number, outcome == AgentTurnOutcome.Completed, outcome.ToString(), "cpu", "Cpu", 200));
        }

        var summary = AgentBenchCommand.Summarize(samples, peakWorkingSetBytes: 4096);
        var report = new AgentBenchCommand.Report(AgentBenchCommand.ReportSchema, 1, 5, "cpu", "reuse-requested",
            KapiSimFixture.Hash("model"), KapiSimFixture.Hash("fixture"), 4096, "on", 64, [], 25, summary, samples, "commit", "runtime");
        var json = JsonSerializer.Serialize(report, KapiSimFixture.JsonOptions);
        Assert.Multiple(() =>
        {
            Assert.That(provider.SeenSeeds, Is.EqualTo(ExpectedSeeds), "O aquecimento foi executado.");
            Assert.That(samples.Select(sample => sample.Iteration), Is.EqualTo(MeasuredIterations));
            Assert.That((summary.Turns, summary.Passed, summary.AnsweredTurns), Is.EqualTo((5, 2, 2)));
            Assert.That(summary.FirstAnswerMsMean, Is.EqualTo(20));
            Assert.That(summary.FirstAnswerMsP95, Is.EqualTo(30));
            Assert.That(summary.ReasoningTokens, Is.EqualTo(10));
            Assert.That(summary.ReasoningBudgetExceededTurns, Is.EqualTo(1));
            Assert.That((summary.InvalidEnvelopeTurns, summary.OutsidePlanTurns, summary.ToolCallLimitTurns), Is.EqualTo((1, 1, 1)));
            Assert.That(samples[0].CacheReusedTokens, Is.EqualTo(7));
            Assert.That(samples[2].TokensPerSecond, Is.Null, "Sem contagem observada, não inventar taxa.");
            Assert.That(summary.TokensPerSecondMean, Is.EqualTo(50));
            Assert.That(summary.PeakWorkingSetBytes, Is.EqualTo(4096));
            Assert.That(json, Does.Contain("kapilab-agent-bench-report-v1").And.Contain("OutsideTurnPlan")
                .And.Contain(KapiSimFixture.Hash(answer)).And.Not.Contain(prompt).And.Not.Contain(reasoning).And.Not.Contain(answer));
        });
    }

    private static AgentProviderEvent Rejected(LocalToolCallRejection detail) =>
        new(AgentEventKind.AgentError, "InvalidToolCallFormat") { ToolCallRejection = detail };

    private static AgentProviderEvent[] Answer(string reasoning, string answer, bool truncated)
    {
        var message = AgentMessageId.New();
        return
        [
            new(AgentEventKind.ReasoningStarted),
            new(AgentEventKind.ReasoningDelta, reasoning),
            new(AgentEventKind.ReasoningCompleted) { ReasoningTokens = 3, ReasoningTruncatedByBudget = truncated },
            new(AgentEventKind.UsageUpdated) { Usage = new("step:1", AgentUsageScope.CallTotal, 0,
                LocalAgentProvider.GenerationUsageSource, OutputTokens: 4, CacheReadTokens: 0) },
            new(AgentEventKind.ReasoningStarted),
            new(AgentEventKind.ReasoningCompleted) { ReasoningTokens = 2 },
            new(AgentEventKind.MessageStarted, MessageId: message),
            new(AgentEventKind.MessageDelta, answer, MessageId: message),
            new(AgentEventKind.MessageCompleted, MessageId: message),
            new(AgentEventKind.UsageUpdated) { Usage = new("step:2", AgentUsageScope.CallTotal, 0,
                LocalAgentProvider.GenerationUsageSource, OutputTokens: 6, CacheReadTokens: 7) },
        ];
    }

    private sealed class FakeProvider(Func<int?, AgentProviderEvent[]> steps) : IAgentProvider
    {
        public string ProviderId => LocalAgentProvider.Id;
        public bool IsLocal => true;
        public List<int?> SeenSeeds { get; } = [];
        public Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken) =>
            Task.FromResult<IAgentSession>(new Session(this));

        private sealed class Session(FakeProvider provider) : IAgentSession
        {
            public bool SupportsReasoning => true;
            public IReadOnlyCollection<string> ProviderErrorCodes => ["InvalidToolCallFormat"];
            public async IAsyncEnumerable<AgentProviderEvent> RunTurnAsync(AgentTurnRequest request,
                [EnumeratorCancellation] CancellationToken cancellationToken)
            {
                provider.SeenSeeds.Add(request.SamplingSeed);
                foreach (var item in provider.GetSteps(request.SamplingSeed))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await Task.Yield();
                    yield return item;
                }
            }
            public Task SubmitApprovalAsync(AgentApprovalDecision decision, CancellationToken cancellationToken) => throw new NotSupportedException();
            public Task SubmitToolResultAsync(AgentToolResult result, CancellationToken cancellationToken) => throw new NotSupportedException();
            public Task CancelTurnAsync(AgentTurnId turnId, CancellationToken cancellationToken) => Task.CompletedTask;
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }

        private AgentProviderEvent[] GetSteps(int? seed) => steps(seed);
    }
}
