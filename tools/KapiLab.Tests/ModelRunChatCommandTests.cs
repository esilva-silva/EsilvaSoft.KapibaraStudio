using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.KapiLab.Cli;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using NUnit.Framework;
using static EsilvaSoft.KapibaraStudio.KapiLab.Tests.ModelRunChatCommandTestsChatServiceFake;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

[TestFixture]
public sealed class ModelRunChatCommandTests
{
    private static readonly AutocompleteSettings Settings = new()
    {
        ModelPath = "package", ContextTokens = 4096, MaximumCompletionTokens = 128,
    };

    [Test]
    public void ParserAcceptsOnlyVersionedSingleUserMessageWithBoundedIdAndContent()
    {
        var record = ModelRunChatCommand.ParseLine("{\"schema\":\"kapilab-chat-input-v1\",\"id\":\"turno-1\",\"message\":\"Olá\"}");
        Assert.Multiple(() =>
        {
            Assert.That(record.Id, Is.EqualTo("turno-1"));
            Assert.That(record.Message, Is.EqualTo("Olá"));
        });
        Assert.Throws<InvalidDataException>(() => ModelRunChatCommand.ParseLine("{\"schema\":\"unknown\",\"id\":\"x\",\"message\":\"olá\"}"));
        Assert.Throws<InvalidDataException>(() => ModelRunChatCommand.ParseLine("{\"schema\":\"kapilab-chat-input-v1\",\"id\":\"x\",\"message\":\"olá\",\"tools\":[]}"));
        Assert.Throws<InvalidDataException>(() => ModelRunChatCommand.ParseLine("{\"schema\":\"kapilab-chat-input-v1\",\"id\":\"x\",\"id\":\"y\",\"message\":\"olá\"}"));
        Assert.Throws<InvalidDataException>(() => ModelRunChatCommand.ParseLine(JsonSerializer.Serialize(new
        {
            schema = ModelRunChatCommand.InputSchema, id = "x", message = new string('a', 8193),
        })));
        Assert.Throws<InvalidDataException>(() => ModelRunChatCommand.ParseLine(JsonSerializer.Serialize(new
        {
            schema = ModelRunChatCommand.InputSchema, id = new string('x', 129), message = "olá",
        })));
        Assert.Throws<InvalidDataException>(() => ModelRunChatCommand.ParseLine(new string('x', 16_385)));
        Assert.Throws<UnauthorizedAccessException>(() => ModelRunChatCommand.ParseLine("{\"schema\":\"kapilab-chat-input-v1\",\"id\":\"x\",\"message\":\"password=secret\"}"));
    }

    [Test]
    public void ContextBudgetIsCappedByTheModelAndDefaultsToItsEffectiveWindow()
    {
        Assert.Multiple(() =>
        {
            Assert.That(ModelRunChatCommand.IsContextTokenRequestValid(null), Is.True);
            Assert.That(ModelRunChatCommand.IsContextTokenRequestValid(64), Is.True);
            Assert.That(ModelRunChatCommand.IsContextTokenRequestValid(AutocompleteSettings.AbsoluteContextMaximum), Is.True);
            Assert.That(ModelRunChatCommand.IsContextTokenRequestValid(63), Is.False);
            Assert.That(ModelRunChatCommand.IsContextTokenRequestValid(AutocompleteSettings.AbsoluteContextMaximum + 1), Is.False);
            Assert.That(ModelRunChatCommand.ResolveContextTokens(Definition, null), Is.EqualTo(4096));
            Assert.That(ModelRunChatCommand.ResolveContextTokens(Definition, 1024), Is.EqualTo(1024));
            Assert.That(ModelRunChatCommand.ResolveContextTokens(Definition, 8192), Is.EqualTo(4096));
        });
    }

    [Test]
    public async Task UsesChatRoleAndTypedPromptAndEmitsActualChunksAfterCompleteTurn()
    {
        var fake = new ModelRunChatCommandTestsChatServiceFake { Chunks = ["Olá", " mundo"] };
        using var output = new StringWriter();
        var explicitBudget = Settings with { ContextTokens = 1024 };
        var exit = await ModelRunChatCommand.RunRecordsAsync(fake, Definition, explicitBudget,
            [new("turno-1", "Pergunta")], output);
        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        using var first = JsonDocument.Parse(lines[0]);
        using var last = JsonDocument.Parse(lines[^1]);
        Assert.Multiple(() =>
        {
            Assert.That(exit, Is.EqualTo(0));
            Assert.That(fake.Role, Is.EqualTo(LocalModelRole.Chat));
            Assert.That(fake.Priority, Is.EqualTo(AiRequestPriority.Interactive));
            Assert.That(fake.Request?.ChatPrompt?.Messages.Single().Role, Is.EqualTo("user"));
            Assert.That(fake.Request?.ChatPrompt?.Messages.Single().Content, Is.EqualTo("Pergunta"));
            Assert.That(fake.Request?.ChatPrompt?.ToolsJson, Is.Null);
            Assert.That(fake.Request?.ChatPrompt?.DisableReasoning, Is.False);
            Assert.That(fake.Request?.MaximumTokens, Is.EqualTo(128));
            Assert.That(fake.Request?.ContextTokens, Is.EqualTo(1024));
            Assert.That(first.RootElement.GetProperty("text").GetString(), Is.EqualTo("Olá"));
            Assert.That(last.RootElement.GetProperty("kind").GetString(), Is.EqualTo("final"));
            Assert.That(last.RootElement.GetProperty("contextWindowTokens").GetInt32(), Is.EqualTo(1024));
            Assert.That(last.RootElement.GetProperty("maximumCompletionTokens").GetInt32(), Is.EqualTo(128));
        });
    }

    [Test]
    public async Task SecretAcrossChunkBoundarySuppressesAllText()
    {
        var fake = new ModelRunChatCommandTestsChatServiceFake { Chunks = ["pass", "word=abc"] };
        using var output = new StringWriter();
        var exit = await ModelRunChatCommand.RunRecordsAsync(fake, Definition, Settings,
            [new("x", "Pergunta")], output);
        Assert.Multiple(() =>
        {
            Assert.That(exit, Is.EqualTo(8));
            Assert.That(output.ToString(), Does.Contain("privacy_output"));
            Assert.That(output.ToString(), Does.Not.Contain("word=abc"));
        });
    }

    [Test]
    public async Task CancelledTurnEmitsOnlyErrorAndExitTwelve()
    {
        var fake = new ModelRunChatCommandTestsChatServiceFake();
        using var output = new StringWriter();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var exit = await ModelRunChatCommand.RunRecordsAsync(fake, Definition, Settings,
            [new("x", "Pergunta")], output, cancellation.Token);
        Assert.Multiple(() =>
        {
            Assert.That(exit, Is.EqualTo(12));
            Assert.That(output.ToString(), Does.Contain("cancelled"));
            Assert.That(output.ToString(), Does.Not.Contain("texto"));
        });
    }


}
