using System.Text.Json.Nodes;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using NUnit.Framework;
using static EsilvaSoft.KapibaraStudio.Application.Agents.AgentProductToolNames;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// Package 5 of kapibara-tools-v2: read_file over read_workspace_file, propose_file_edit with the attached tab as the
/// default target, validation of the proposed code and the closest passage of a failed edit, and create_workspace_file,
/// all composed in the local session (docs/MVP/contratos/tools-agentes-v2.md).
/// </summary>
[TestFixture]
public sealed class LocalAgentToolsV2FilesTests
{
    private static readonly Guid Connection = Guid.Parse("6f1c2d3e-4b5a-4c6d-8e7f-001122334455");
    private static readonly string[] Plan = [GetWorkspaceContext, GetCachedSchema, ProposeFileEdit, ReadWorkspaceFile, CreateWorkspaceFile];
    private static readonly string[] OnlyRead = [ReadWorkspaceFile];
    private static readonly string[] ProposeThenSchema = [ProposeFileEdit, GetCachedSchema];
    private static readonly string[] ProposeThenRead = [ProposeFileEdit, ReadWorkspaceFile];
    private static readonly string[] ProposeReadSchema = [ProposeFileEdit, ReadWorkspaceFile, GetCachedSchema];
    private static readonly string[] OnlyPropose = [ProposeFileEdit];
    private static readonly string[] TwoFixes = ["stauts->status", "totl->total"];
    private static readonly string[] SortLine = ["  .sort({ total: -1 })"];
    private static readonly string[] FindLine = ["db.pedidos.find({ status: \"pago\" })"];
    private static readonly string[] FirstLines = ["// relatório", "db.pedidos.find({ status: \"pago\" })"];

    private const string Buffer = "db.pedidos.find({ status: \"pago\" })\n  .sort({ total: -1 })\n  .limit(10)\n";
    private const string Receipt = """{"status":"registered","proposalId":"7d1f6c44-2f3b-4d0e-9a1c-0b7a5e4c3d21","added":1,"removed":1,"hunks":1}""";
    private const string Schema = """
        {"available":true,"source":"sampled","freshness":"fresh","sampleSize":200,"truncated":false,"fields":[
         {"path":"_id","types":[{"type":"objectId","count":200}],"primaryType":"objectId","occurrence":1},
         {"path":"status","types":[{"type":"string","count":200}],"primaryType":"string","occurrence":1},
         {"path":"total","types":[{"type":"decimal","count":200}],"primaryType":"decimal","occurrence":1}]}
        """;

    private static LocalAgentToolV2Scope Scope(string[]? plan = null, bool tab = true, int maximumBytes = 6144) =>
        new(Connection, "loja", "pedidos", (plan ?? Plan).ToHashSet(StringComparer.Ordinal), tab, maximumBytes, tab ? Buffer : null);

    private static AgentToolResult Ok(string data) =>
        new(AgentSessionId.New(), AgentTurnId.New(), AgentToolCallId.New(), AgentToolResultStatus.Succeeded, data);

    private static AgentToolResult Failed(string code) =>
        new(AgentSessionId.New(), AgentTurnId.New(), AgentToolCallId.New(), AgentToolResultStatus.Failed, ErrorCode: code);

    private static string Window(string path, int start, IEnumerable<string> lines, int total) =>
        new JsonObject
        {
            ["path"] = path, ["startLine"] = start, ["lines"] = new JsonArray([.. lines.Select(static line => (JsonNode?)line)]),
            ["totalLines"] = total, ["active"] = false,
        }.ToJsonString();

    private static (LocalAgentToolV2Outcome Outcome, List<LocalAgentV1Read> Reads) Drive(string tool, string arguments,
        Func<LocalAgentV1Read, AgentToolResult> answer, LocalAgentToolV2Scope? scope = null)
    {
        var run = LocalAgentToolV2Run.Start(tool, arguments, scope ?? Scope());
        var reads = new List<LocalAgentV1Read>();
        foreach (var read in run.Reads)
        {
            reads.Add(read);
            run.Last = answer(read);
        }
        return (run.Outcome!, reads);
    }

    private static AgentToolResult Default(LocalAgentV1Read read) => read.Name switch
    {
        ProposeFileEdit => Ok(Receipt),
        GetCachedSchema => Ok(Schema),
        _ => Ok(Window("scripts/a.js", 1, ["db.pedidos.find({ status: \"pago\" })"], 1)),
    };

    [Test]
    public void ReadFileSendsTheLinesAsTheyAreWithTheirStartLine()
    {
        var (outcome, reads) = Drive(AgentToolCatalogV2.ReadFile, """{"path":"scripts/relatorio.js"}""",
            _ => Ok(Window("scripts/relatorio.js", 1, FirstLines, 2)));

        Assert.Multiple(() =>
        {
            Assert.That(reads.Select(static read => read.Name), Is.EqualTo(OnlyRead));
            Assert.That(reads[0].ArgumentsJson, Is.EqualTo("""{"path":"scripts/relatorio.js","startLine":1,"lines":2000}"""));
            Assert.That(JsonNode.DeepEquals(outcome.Data, JsonNode.Parse("""
                {"path":"scripts/relatorio.js","startLine":1,"totalLines":2,"lines":["// relatório","db.pedidos.find({ status: \"pago\" })"]}
                """)), Is.True, outcome.Data?.ToJsonString());
            Assert.That(outcome.Cut, Is.False);
            Assert.That(outcome.Next, Is.Null);
        });
    }

    [Test]
    public void ReadFileCutsAtWholeLinesAndPointsNextAfterThem()
    {
        var lines = Enumerable.Range(1, 200).Select(static index => $"// linha {index} " + new string('x', 40)).ToList();

        var (outcome, _) = Drive(AgentToolCatalogV2.ReadFile, """{"path":"a.js","startLine":11}""",
            _ => Ok(Window("a.js", 11, lines.Skip(10), 200)), Scope(maximumBytes: 1024));

        var kept = outcome.Data!["lines"]!.AsArray().Count;
        Assert.Multiple(() =>
        {
            Assert.That(kept, Is.GreaterThan(0).And.LessThan(190));
            Assert.That(outcome.Cut, Is.True);
            Assert.That(outcome.Next!.ToJsonString(), Is.EqualTo($$"""{"path":"a.js","startLine":{{11 + kept}}}"""));
            Assert.That(LocalAgentToolResponseV2.MessageBytes(outcome.Data, true, outcome.Next), Is.LessThanOrEqualTo(1024));
        });
    }

    [Test]
    public void ReadFileWithAWindowThatEndsBeforeTheFileStillPointsNext()
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.ReadFile, """{"path":"a.js","lines":1}""",
            _ => Ok(Window("a.js", 1, ["// a"], 3)));

        Assert.Multiple(() =>
        {
            Assert.That(outcome.Cut, Is.False, "a janela pedida coube inteira");
            Assert.That(outcome.Next!.ToJsonString(), Is.EqualTo("""{"path":"a.js","startLine":2}"""));
        });
    }

    [TestCase("NotFound")]
    [TestCase("Excluded")]
    [TestCase("NotText")]
    public void ReadFilePassesTheRuntimeRefusalOn(string code)
    {
        var (outcome, _) = Drive(AgentToolCatalogV2.ReadFile, """{"path":"a.js"}""", _ => Failed(code));

        Assert.That(outcome.ErrorCode, Is.EqualTo(code));
    }

    [Test]
    public void ReadFileWithoutTheRuntimeReadInThePlanIsDeniedWithoutReading()
    {
        var (outcome, reads) = Drive(AgentToolCatalogV2.ReadFile, """{"path":"a.js"}""", Default, Scope([ProposeFileEdit]));

        Assert.Multiple(() =>
        {
            Assert.That(outcome.ErrorCode, Is.EqualTo(AgentToolValidation.PermissionDenied));
            Assert.That(reads, Is.Empty);
        });
    }

    [Test]
    public void AProposalWithoutPathOrTargetGoesToTheAttachedTabAndIsChecked()
    {
        var (outcome, reads) = Drive(ProposeFileEdit,
            """{"edits":[{"old_text":"status: \"pago\"","new_text":"status: \"pagi\""}]}""", Default);

        Assert.Multiple(() =>
        {
            Assert.That(reads.Select(static read => read.Name), Is.EqualTo(ProposeThenSchema));
            Assert.That(JsonNode.Parse(reads[0].ArgumentsJson)!["target"]!.GetValue<string>(), Is.EqualTo("active_buffer"));
            Assert.That(JsonNode.Parse(reads[0].ArgumentsJson)!["validate"], Is.Null, "validate não vai para o v1");
            Assert.That(outcome.Data!["status"]!.GetValue<string>(), Is.EqualTo("registered"));
            Assert.That(outcome.Data["proposalId"], Is.Null, "o id interno não vai ao modelo");
            Assert.That(outcome.Data["hunks"]!.GetValue<int>(), Is.EqualTo(1));
            Assert.That(outcome.Data["issues"]!.AsArray(), Is.Empty, "\"pagi\" é um valor, não um campo");
        });
    }

    [Test]
    public void TheIssuesOfTheProposedCodeComeWithTheReceipt()
    {
        var (outcome, _) = Drive(ProposeFileEdit,
            """{"new_content":"db.pedidos.find({ stauts: \"pago\" }).sort({ totl: -1 })"}""", Default);

        var issues = outcome.Data!["issues"]!.AsArray().Select(static issue => issue!["msg"] + "->" + issue["fix"]).ToList();
        Assert.Multiple(() =>
        {
            Assert.That(outcome.Data["status"]!.GetValue<string>(), Is.EqualTo("registered"), "a proposta fica registrada mesmo assim");
            Assert.That(issues, Is.EqualTo(TwoFixes));
        });
    }

    [Test]
    public void ValidateFalseSkipsTheCheck()
    {
        var (outcome, reads) = Drive(ProposeFileEdit, """{"new_content":"db.pedidos.find({ stauts: 1 })","validate":false}""", Default);

        Assert.Multiple(() =>
        {
            Assert.That(reads.Select(static read => read.Name), Is.EqualTo(OnlyPropose));
            Assert.That(outcome.Data!["issues"], Is.Null);
        });
    }

    [Test]
    public void APathEditOfAScriptIsCheckedOnTheFileItWasAppliedTo()
    {
        var (outcome, reads) = Drive(ProposeFileEdit,
            """{"path":"scripts/a.js","edits":[{"old_text":"pago","new_text":"pendente"}]}""", Default);

        Assert.Multiple(() =>
        {
            Assert.That(reads.Select(static read => read.Name), Is.EqualTo(ProposeReadSchema), "lê o arquivo só depois de registrar");
            Assert.That(outcome.Data!["issues"]!.AsArray(), Is.Empty);
        });
    }

    [Test]
    public void APathEditOfAnythingElseIsNotChecked()
    {
        var (outcome, reads) = Drive(ProposeFileEdit,
            """{"path":"README.md","edits":[{"old_text":"pago","new_text":"pendente"}]}""", Default);

        Assert.Multiple(() =>
        {
            Assert.That(reads.Select(static read => read.Name), Is.EqualTo(OnlyPropose));
            Assert.That(outcome.Data!["issues"], Is.Null);
        });
    }

    [Test]
    public void AFailedEditOnTheTabGetsTheClosestPassageAsItsCandidate()
    {
        var (outcome, reads) = Drive(ProposeFileEdit,
            """{"edits":[{"old_text":".sort({ total: 1 })","new_text":".sort({ total: -1 })"}]}""",
            read => read.Name == ProposeFileEdit ? Failed(ProposalErrors.EditNotApplicable) : Default(read));

        Assert.Multiple(() =>
        {
            Assert.That(reads.Select(static read => read.Name), Is.EqualTo(OnlyPropose), "o buffer anexado já está na sessão");
            Assert.That(outcome.ErrorCode, Is.EqualTo(ProposalErrors.EditNotApplicable));
            Assert.That(outcome.Candidates, Is.EqualTo(SortLine));
            Assert.That(outcome.Hint, Does.Contain("candidates"));
        });
    }

    [Test]
    public void AFailedEditOnAFileReadsItForThePassage()
    {
        var (outcome, reads) = Drive(ProposeFileEdit,
            """{"path":"scripts/a.js","edits":[{"old_text":"status: 'pago'","new_text":"status: 'x'"}]}""",
            read => read.Name == ProposeFileEdit ? Failed(ProposalErrors.EditNotApplicable) : Default(read));

        Assert.Multiple(() =>
        {
            Assert.That(reads.Select(static read => read.Name), Is.EqualTo(ProposeThenRead));
            Assert.That(outcome.Candidates, Is.EqualTo(FindLine));
        });
    }

    [Test]
    public void AnAmbiguousOldTextAsksForANeighbouringLine()
    {
        var passage = LocalAgentEditPassage.Passage("a\nb\na\n", [("a", "c")]);

        Assert.Multiple(() =>
        {
            Assert.That(passage!.Value.Hint, Does.Contain("mais de uma vez"));
            Assert.That(passage.Value.Text, Is.Null);
        });
    }

    [Test]
    public void EditsAreFollowedInOrderAndNothingUnrelatedIsOffered()
    {
        Assert.Multiple(() =>
        {
            Assert.That(LocalAgentEditPassage.Passage("um\ndois\n", [("um", "1"), ("1\ndois", "x")]), Is.Null, "todas aplicam");
            Assert.That(LocalAgentEditPassage.Passage("um\ndois\n", [("zzzzzzzz", "x")])!.Value.Text, Is.Null, "nada parecido");
        });
    }

    [Test]
    public void WithoutAnAttachedTabAProposalNeedsAPath()
    {
        var (outcome, reads) = Drive(ProposeFileEdit, """{"new_content":"x"}""", Default, Scope(tab: false));

        Assert.Multiple(() =>
        {
            Assert.That(outcome.ErrorCode, Is.EqualTo(AgentToolValidation.InvalidArguments));
            Assert.That(outcome.Hint, Does.Contain("path"));
            Assert.That(reads, Is.Empty);
        });
    }

    [Test]
    public void AWrongPathWithTheTabAttachedPointsToTheTab()
    {
        var (outcome, _) = Drive(ProposeFileEdit, """{"path":"Aba sem título","new_content":"x"}""",
            read => read.Name == ProposeFileEdit ? Failed(ProposalErrors.NotFound) : Default(read));

        Assert.That(outcome.Hint, Does.Contain("omita path"));
    }

    [Test]
    public void CreateWorkspaceFileIsTheV1Call()
    {
        var (outcome, reads) = Drive(CreateWorkspaceFile, """{"path":"scripts/novo.js","content":"db.a.find()"}""",
            _ => Ok("""{"status":"created","path":"scripts/novo.js","bytes":11}"""));

        Assert.Multiple(() =>
        {
            Assert.That(reads.Single().ArgumentsJson, Is.EqualTo("""{"path":"scripts/novo.js","content":"db.a.find()"}"""));
            Assert.That(JsonNode.DeepEquals(outcome.Data, JsonNode.Parse("""{"status":"created","path":"scripts/novo.js","bytes":11}""")), Is.True);
        });
    }

    [Test]
    public void CreateWorkspaceFilePassesAnExistingFileOn()
    {
        var (outcome, _) = Drive(CreateWorkspaceFile, """{"path":"a.js","content":"x"}""", _ => Failed("FileAlreadyExists"));

        Assert.That(outcome.ErrorCode, Is.EqualTo("FileAlreadyExists"));
    }

    [Test]
    public void TheV2HintsOfFileErrorsDoNotAskForTargetActiveBuffer()
    {
        foreach (var (tool, code) in new[]
                 {
                     (ProposeFileEdit, ProposalErrors.TargetNotPermitted), (ProposeFileEdit, ProposalErrors.NoWorkspace),
                     (ProposeFileEdit, ProposalErrors.NotFound), (AgentToolCatalogV2.ReadFile, ProposalErrors.NotFound),
                     (CreateWorkspaceFile, "FileAlreadyExists"),
                 })
        {
            var hint = LocalAgentToolGuidance.Error(tool, code, null, null, catalogV2: true)["hint"]?.GetValue<string>();
            Assert.That(hint, Is.Not.Null.And.Not.Contain("active_buffer"), tool + "/" + code);
        }
    }

    [Test]
    public void TheV2PromptDescribesTheShortProposalRules()
    {
        var plan = AgentModePolicy.Plan(AgentOperationMode.Agent, AgentProviderPermissions.Default(LocalAgentProvider.Id) with
        {
            ExternalDestinationConsentAt = DateTimeOffset.UtcNow,
            Workspace = new AgentWorkspacePermissions { UseFilesFolder = true },
            DataSending = new AgentDataSendingPermissions { ActiveFile = true, WorkspaceFiles = true },
            EditProposals = new AgentEditProposalPermissions { ActiveFile = true, OtherWorkspaceFiles = true },
        }, new AgentPlatformFacts(HasWorkspaceFolder: true, ProductToolsAvailable: true, NativeToolsAvailable: false));
        var prompt = AgentSystemPromptBuilder.Build(new AgentSystemPromptContext(plan));
        var announced = AgentToolCatalogV2.Announced([.. plan.ProductTools], AgentToolCatalogV2.Implemented.Contains);

        var v2 = AgentSystemPromptBuilder.WithAnnouncedTools(prompt, plan, announced);

        Assert.Multiple(() =>
        {
            Assert.That(prompt, Does.Contain("target=\"active_buffer\""), "o v1 continua igual");
            Assert.That(v2, Does.Not.Contain("active_buffer").And.Contain("Sem path, vale a aba anexada; para outro arquivo, leia-o com read_file antes."));
            Assert.That(v2, Does.Not.Contain("read_workspace_file"));
            Assert.That(announced, Does.Contain(AgentToolCatalogV2.ReadFile).And.Not.Contain(ReadWorkspaceFile));
        });
    }
}
