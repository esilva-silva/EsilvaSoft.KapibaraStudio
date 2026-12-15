using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Infrastructure.Agents.CodexAppServer;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Codex;

/// <summary>Experimental Codex subscription adapter. It never uses an OpenAI API key or API transport.</summary>
public sealed class CodexSubscriptionAgentProvider : IAgentProvider, IAsyncDisposable
{
    public const string Id = "codex-subscription";
    public const string DisplayName = "Codex — assinatura ChatGPT";
    private readonly CodexSubscriptionAgentProviderOptions _options;
    private readonly IAgentToolRegistry? _tools;
    private readonly IAgentWorkspaceDirectoryProbe _directories;
    private readonly Func<CancellationToken, Task<ICodexAppServerConnection>> _connect;
    private readonly SemaphoreSlim _accountGate = new(1, 1);
    private int _disposed;

    public CodexSubscriptionAgentProvider(CodexSubscriptionAgentProviderOptions options,
        ICodexAppServerProcessLauncher processLauncher, IAgentWorkspaceDirectoryProbe directories,
        IAgentToolRegistry? tools = null)
        : this(options, tools, token => StartAsync(options, processLauncher, token), directories)
    {
        ArgumentNullException.ThrowIfNull(processLauncher);
    }

    internal CodexSubscriptionAgentProvider(CodexSubscriptionAgentProviderOptions options, IAgentToolRegistry? tools,
        Func<CancellationToken, Task<ICodexAppServerConnection>> connect, IAgentWorkspaceDirectoryProbe directories)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _tools = tools;
        _directories = directories ?? throw new ArgumentNullException(nameof(directories));
        _connect = connect ?? throw new ArgumentNullException(nameof(connect));
    }

    public string ProviderId => Id;
    public bool IsLocal => false;
    public AgentProviderDescriptor Describe() => new(Id, DisplayName,
        [AgentAuthenticationMethod.OfficialAppServerDelegated], Capabilities);

    // Experimental App Server: these are contract-tested capabilities, not production-homologated claims.
    internal static AgentProviderCapabilities Capabilities { get; } = new()
    {
        Chat = true, Streaming = true, ToolCalling = true, Sessions = true, ModelSelection = true,
        TurnPlan = true, UsesNetwork = true, Evidence = AgentCapabilityEvidence.AutomatedContract,
    };

    /// <summary>Checks only the Codex-managed ChatGPT account; it never returns identity or credential material.</summary>
    public async Task<CodexSubscriptionStatus> GetSubscriptionStatusAsync(CancellationToken cancellationToken = default)
    {
        await _accountGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var flow = await CreateAccountFlowAsync(cancellationToken).ConfigureAwait(false);
            return await flow.GetStatusAsync(cancellationToken).ConfigureAwait(false);
        }
        finally { _accountGate.Release(); }
    }

    public ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0) _accountGate.Dispose();
        return ValueTask.CompletedTask;
    }

    /// <summary>Runs the official Codex browser login; the callback receives only a validated OpenAI HTTPS URL.</summary>
    public async Task<bool> LoginAsync(Func<Uri, CancellationToken, Task> openBrowser,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(openBrowser);
        await _accountGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var flow = await CreateAccountFlowAsync(cancellationToken).ConfigureAwait(false);
            var login = await flow.BeginLoginAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                await openBrowser(login.AuthorizationUrl, cancellationToken).ConfigureAwait(false);
                return await flow.WaitForLoginAsync(login.LoginId, cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                try { await flow.CancelLoginAsync(login.LoginId, CancellationToken.None).ConfigureAwait(false); }
                catch (Exception) { }
                throw;
            }
        }
        finally { _accountGate.Release(); }
    }

    /// <summary>Performs a Codex-managed global logout after an explicit user confirmation.</summary>
    public async Task LogoutAsync(bool confirmed, CancellationToken cancellationToken = default)
    {
        await _accountGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await using var flow = await CreateAccountFlowAsync(cancellationToken).ConfigureAwait(false);
            await flow.LogoutAsync(confirmed, cancellationToken).ConfigureAwait(false);
        }
        finally { _accountGate.Release(); }
    }

    private async Task<CodexAppServerAccountFlow> CreateAccountFlowAsync(CancellationToken cancellationToken)
    {
        var connection = await _connect(cancellationToken).ConfigureAwait(false);
        try { return await CodexAppServerAccountFlow.InitializeAsync(connection, cancellationToken).ConfigureAwait(false); }
        catch { await connection.DisposeAsync().ConfigureAwait(false); throw; }
    }

    public async Task<AgentProviderStatus> GetStatusAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = await _connect(cancellationToken).ConfigureAwait(false);
            await InitializeAsync(connection, cancellationToken).ConfigureAwait(false);
            var account = await ReadAccountAsync(connection, cancellationToken).ConfigureAwait(false);
            if (account is null)
                return new(false, AgentProviderAuthState.NotConfigured, AgentProviderCapabilities.None with { UsesNetwork = true }, unavailableCode: "ChatGptAccountRequired");
            var models = await ReadModelsAsync(connection, cancellationToken).ConfigureAwait(false);
            return new(true, AgentProviderAuthState.Configured, Capabilities, models, models.Count > 0 ? models[0] : null);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
        catch (Exception)
        {
            return new(false, AgentProviderAuthState.Unknown, AgentProviderCapabilities.None with { UsesNetwork = true }, unavailableCode: "CodexAppServerUnavailable");
        }
    }

    public async Task<IAgentSession> CreateSessionAsync(AgentSessionOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!string.Equals(options.ProviderId, Id, StringComparison.Ordinal))
            throw new ArgumentException("A sessão não pertence ao provider Codex por assinatura.", nameof(options));
        var connection = await _connect(cancellationToken).ConfigureAwait(false);
        try
        {
            await InitializeAsync(connection, cancellationToken).ConfigureAwait(false);
            if (await ReadAccountAsync(connection, cancellationToken).ConfigureAwait(false) is null)
                throw new InvalidOperationException("Uma conta ChatGPT autenticada é necessária para usar o Codex por assinatura.");
            var models = await ReadModelsAsync(connection, cancellationToken).ConfigureAwait(false);
            var model = string.IsNullOrWhiteSpace(options.ModelId) ? (models.Count > 0 ? models[0] : null) : options.ModelId;
            if (model is null || !models.Contains(model, StringComparer.Ordinal))
                throw new InvalidOperationException("O modelo Codex selecionado não está disponível para a conta ChatGPT.");
            var session = new CodexSubscriptionAgentSession(connection, _tools, model, options, _directories);
            connection = null!;
            return session;
        }
        finally
        {
            if (connection is not null) await connection.DisposeAsync().ConfigureAwait(false);
        }
    }

    private static async Task InitializeAsync(ICodexAppServerConnection connection, CancellationToken token)
    {
        var result = await connection.RequestAsync("initialize", new
        {
            clientInfo = new { name = "kapibarastudio", title = "EsilvaSoft.KapibaraStudio", version = "0.11.0" },
            capabilities = new { experimentalApi = true },
        }, cancellationToken: token).ConfigureAwait(false);
        if (result.ValueKind != JsonValueKind.Object || !result.TryGetProperty("userAgent", out _))
            throw new InvalidDataException("Codex App Server initialization response failed validation.");
        await connection.NotifyAsync("initialized", new { }, token).ConfigureAwait(false);
    }

    internal static async Task<CodexChatGptAccount?> ReadAccountAsync(ICodexAppServerConnection connection, CancellationToken token)
    {
        var bytes = CodexAccountProtocol.BuildAccountReadRequest(1);
        using var request = JsonDocument.Parse(bytes);
        var result = await connection.RequestAsync(CodexAccountProtocol.AccountReadMethod,
            request.RootElement.GetProperty("params"), cancellationToken: token).ConfigureAwait(false);
        var response = JsonSerializer.SerializeToUtf8Bytes(new { id = 1, result });
        return CodexAccountProtocol.TryParseAccountReadResponse(response, out var account) ? account : null;
    }

    private static async Task<IReadOnlyList<string>> ReadModelsAsync(ICodexAppServerConnection connection, CancellationToken token)
    {
        var result = await connection.RequestAsync("model/list", new { }, cancellationToken: token).ConfigureAwait(false);
        if (result.ValueKind != JsonValueKind.Object || !result.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
            throw new InvalidDataException("Codex model list failed validation.");
        var models = new List<string>();
        foreach (var item in data.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("model", out var model) &&
                model.ValueKind == JsonValueKind.String && model.GetString() is { Length: > 0 and <= 128 } id &&
                !id.Any(char.IsControl) && !models.Contains(id, StringComparer.Ordinal)) models.Add(id);
        }
        if (models.Count == 0) throw new InvalidDataException("Codex returned no usable subscription models.");
        return models;
    }

    private static Task<ICodexAppServerConnection> StartAsync(CodexSubscriptionAgentProviderOptions options,
        ICodexAppServerProcessLauncher processLauncher, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return Task.FromResult<ICodexAppServerConnection>(new CodexAppServerConnection(
            CodexAppServerJsonRpcTransport.Start(processLauncher, options.ExecutablePath,
                options.WorkingDirectory, options.CodexHome)));
    }
}
