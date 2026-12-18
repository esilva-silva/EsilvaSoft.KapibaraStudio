using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

/// <summary>
/// read_workspace_file, the runtime read behind the v2 read_file: planned only for the local agent next to a workspace-file
/// proposal, never announced, and bound by the same path, permission and redaction rules as propose_file_edit.
/// </summary>
[TestFixture]
public sealed class AgentReadWorkspaceFileTests
{
    private const string Read = AgentToolRegistry.ReadWorkspaceFileToolName;
    private const string Local = LocalAgentProvider.Id;
    private static readonly string[] ThirdLine = ["db.pedidos.find({})"];
    private static readonly string[] BufferLines = ["db.a.find()", "db.b.find()"];

    [Test]
    public void OnlyTheLocalAgentWithWorkspaceFilePermissionsPlansTheRead()
    {
        var facts = new AgentPlatformFacts(HasWorkspaceFolder: true, ProductToolsAvailable: true, NativeToolsAvailable: false);
        AgentTurnPlan Plan(string provider, bool workspaceFiles = true, AgentOperationMode mode = AgentOperationMode.Agent) =>
            AgentModePolicy.Plan(mode, Permissions(provider, workspaceFiles), facts);

        Assert.Multiple(() =>
        {
            Assert.That(Plan(Local).ProductTools, Does.Contain(Read).And.Contain(AgentProductToolNames.ProposeFileEdit));
            Assert.That(Plan(AgentProviderIds.ClaudeCodeSubscription).ProductTools, Does.Not.Contain(Read));
            Assert.That(Plan(AgentProviderIds.GitHubCopilotSubscription).ProductTools, Does.Not.Contain(Read));
            Assert.That(Plan(Local, workspaceFiles: false).ProductTools, Does.Not.Contain(Read));
            Assert.That(Plan(Local, mode: AgentOperationMode.Planning).ProductTools, Does.Not.Contain(Read));
            Assert.That(AgentProductToolNames.CategoryOf(Read), Is.EqualTo(AgentConfirmationCategories.NativeFileRead));
        });
    }

    [Test]
    public void TheReadIsNeverAnnouncedByItsOwnName()
    {
        string[] plan = [AgentProductToolNames.ProposeFileEdit, Read];

        Assert.Multiple(() =>
        {
            Assert.That(AgentToolCatalogV2.Announced(plan, static _ => false), Does.Not.Contain(Read));
            Assert.That(AgentToolCatalogV2.Announced(plan, AgentToolCatalogV2.Implemented.Contains), Does.Not.Contain(Read));
            Assert.That(AgentToolCatalogV2.Announced([AgentProductToolNames.ProposeFileEdit], static name => name == AgentToolCatalogV2.ReadFile),
                Does.Not.Contain(AgentToolCatalogV2.ReadFile), "read_file vem da leitura do runtime, não do propose_file_edit");
        });
    }

    [Test]
    public async Task ReadsAWindowOfTheRedactedFile()
    {
        using var test = new Turn();
        test.Rig.WriteFile("scripts/relatorio.js",
            "// relatório\nconst uri = \"mongodb://svc:SENHA-CANARIO@db:27017\";\ndb.pedidos.find({})\n.limit(10)\n");

        var whole = await test.Invoke("""{"path":"scripts/relatorio.js"}""");
        var window = await test.Invoke("""{"path":"scripts/relatorio.js","startLine":3,"lines":1}""");

        Assert.That(whole.Succeeded, Is.True, whole.ErrorCode);
        Assert.That(window.Succeeded, Is.True, window.ErrorCode);
        using var all = JsonDocument.Parse(whole.StructuredContentJson!);
        using var part = JsonDocument.Parse(window.StructuredContentJson!);
        Assert.Multiple(() =>
        {
            Assert.That(all.RootElement.GetProperty("path").GetString(), Is.EqualTo("scripts/relatorio.js"));
            Assert.That(all.RootElement.GetProperty("totalLines").GetInt32(), Is.EqualTo(4), "a quebra final não vira linha");
            Assert.That(all.RootElement.GetProperty("active").GetBoolean(), Is.False);
            Assert.That(whole.StructuredContentJson, Does.Not.Contain("SENHA-CANARIO"), "o texto sai redigido");
            Assert.That(part.RootElement.GetProperty("startLine").GetInt32(), Is.EqualTo(3));
            Assert.That(part.RootElement.GetProperty("lines").EnumerateArray().Select(static line => line.GetString()),
                Is.EqualTo(ThirdLine));
            Assert.That(test.Rig.Sink.Proposals, Is.Empty);
        });
    }

    [TestCase("../fora.txt", "OutsideWorkspace")]
    [TestCase(".env", "Excluded")]
    [TestCase("nao-existe.txt", "NotFound")]
    [TestCase("a.txt:stream", "InvalidPath")]
    [TestCase("binario.dat", "NotText")]
    public async Task RefusesWhatAProposalWouldRefuse(string path, string expected)
    {
        using var test = new Turn();
        test.Rig.WriteFile(".env", "TOKEN=1\n");
        test.Rig.Files.Set(Path.Combine(test.Rig.WorkspaceFolder, "binario.dat"), [0x41, 0x00, 0x42]);
        test.Rig.Files.Set(Path.Combine(Path.GetDirectoryName(test.Rig.WorkspaceFolder)!, "fora.txt"), "x\n"u8.ToArray());

        var result = await test.Invoke(JsonSerializer.Serialize(new { path }));

        Assert.That(result.ErrorCode, Is.EqualTo(expected));
    }

    [TestCase("""{}""")]
    [TestCase("""{"path":"a.txt","startLine":0}""")]
    [TestCase("""{"path":"a.txt","lines":2001}""")]
    [TestCase("""{"path":"a.txt","startLine":"2"}""")]
    [TestCase("""{"path":"a.txt","extra":1}""")]
    public async Task RejectsMalformedArguments(string arguments)
    {
        using var test = new Turn();
        test.Rig.WriteFile("a.txt", "x\n");

        Assert.That((await test.Invoke(arguments)).ErrorCode, Is.EqualTo(AgentToolValidation.InvalidArguments));
    }

    [Test]
    public async Task TheActiveFileIsItsUnsavedBufferAndNeedsTheTurnAttachment()
    {
        using var test = new Turn(buffer: "db.a.find()\r\ndb.b.find()\r\n", attached: true);
        using var removed = new Turn(buffer: "db.a.find()\r\n", attached: false);

        var read = await test.Invoke("""{"path":"app.js"}""");
        var refused = await removed.Invoke("""{"path":"app.js"}""");

        Assert.That(read.Succeeded, Is.True, read.ErrorCode);
        using var json = JsonDocument.Parse(read.StructuredContentJson!);
        Assert.Multiple(() =>
        {
            Assert.That(json.RootElement.GetProperty("active").GetBoolean(), Is.True);
            Assert.That(json.RootElement.GetProperty("lines").EnumerateArray().Select(static line => line.GetString()),
                Is.EqualTo(BufferLines), "o buffer, não o disco");
            Assert.That(refused.ErrorCode, Is.EqualTo("ActiveFileNotAttached"));
        });
    }

    [Test]
    public async Task AnotherProviderCannotCallTheReadEvenIfItsPlanNamesIt()
    {
        using var test = new Turn(provider: AgentProviderIds.GitHubCopilotSubscription);
        test.Rig.WriteFile("a.txt", "x\n");

        Assert.That((await test.Invoke("""{"path":"a.txt"}""")).ErrorCode, Is.EqualTo(AgentToolValidation.UnknownTool),
            "o turno nem expõe a leitura");
    }

    [Test]
    public async Task WithoutTheSendPermissionOfWorkspaceFilesTheReadIsDenied()
    {
        using var test = new Turn(workspaceFiles: false);
        test.Rig.WriteFile("a.txt", "x\n");

        Assert.That((await test.Invoke("""{"path":"a.txt"}""")).ErrorCode, Is.EqualTo(AgentToolValidation.UnknownTool),
            "o turno nem expõe a leitura");
    }

    private static AgentProviderPermissions Permissions(string provider, bool workspaceFiles) =>
        AgentProviderPermissions.Default(provider) with
        {
            ExternalDestinationConsentAt = DateTimeOffset.UtcNow,
            Workspace = new AgentWorkspacePermissions { UseFilesFolder = true },
            DataSending = new AgentDataSendingPermissions { ActiveFile = true, WorkspaceFiles = workspaceFiles },
            EditProposals = new AgentEditProposalPermissions { ActiveFile = true, OtherWorkspaceFiles = true },
        };

    /// <summary>A native chat turn of a provider whose plan names the read.</summary>
    private sealed class Turn : IDisposable
    {
        private readonly AgentPrincipal _principal = new(Guid.NewGuid(), AgentPrincipalOrigin.Internal, 1);
        private readonly Guid _session = Guid.NewGuid();
        private readonly Guid _turn = Guid.NewGuid();
        private readonly string _provider;

        public Turn(string provider = Local, bool workspaceFiles = true, string? buffer = null, bool? attached = null)
        {
            _provider = provider;
            Rig = new AgentSessionToolsTestRig();
            var active = buffer is null ? null : Rig.WriteFile("app.js", "disco\n");
            var permissions = Permissions(provider, workspaceFiles);
            var context = new AgentWorkspaceContext(DateTimeOffset.UtcNow, Rig.WorkspaceFolder, active, active is null ? null : "app.js",
                active is null ? null : "tab-1", 1, buffer);
            var plan = AgentModePolicy.Plan(AgentOperationMode.Agent, Permissions(Local, true),
                new AgentPlatformFacts(HasWorkspaceFolder: true, ProductToolsAvailable: true, NativeToolsAvailable: false));
            Rig.NativeChatScopes.Register(new AgentNativeChatTurnScope(_session, _turn, provider, plan, permissions, context)
            {
                ConversationId = Rig.ConversationId,
                ActiveFileAttachmentResolved = attached ?? false,
                ActiveFileAttachmentMatchesSnapshot = attached ?? false,
            });
        }

        public AgentSessionToolsTestRig Rig { get; }

        public Task<AgentToolInvocationResult> Invoke(string arguments) => Rig.Registry.InvokeAsync(_principal,
            new AgentInvocationContext(_provider, null, _session, _turn),
            _provider == Local ? AgentOutputDestination.Local() : AgentOutputDestination.ProviderExternal(_provider),
            AgentToolOutputScopes.For(Read), Read, arguments);

        public void Dispose() => Rig.Dispose();
    }
}
