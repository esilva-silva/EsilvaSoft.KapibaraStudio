namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

/// <summary>
/// Códigos seguros emitidos em <c>AgentError</c> pelo modo Claude (assinatura). Fixos, ASCII, sem texto do CLI,
/// stderr, prompt, caminhos, e-mail, organização ou token.
/// </summary>
public static class ClaudeCodeErrorCodes
{
    public const string EmptyMessage = "EmptyMessage";
    public const string InputTooLarge = "InputTooLarge";
    public const string ExecutableUnavailable = "ClaudeCodeExecutableUnavailable";
    public const string NotLoggedIn = "ClaudeCodeNotLoggedIn";
    public const string NonSubscriptionAuthentication = "ClaudeCodeNonSubscriptionAuth";
    public const string BlockedEnvironment = "ClaudeCodeBlockedEnvironment";
    public const string AuthStatusUnavailable = "ClaudeCodeAuthStatusUnavailable";
    public const string AuthenticationChanged = "ClaudeCodeAuthenticationChanged";
    public const string StartFailed = "ClaudeCodeStartFailed";
    public const string InitMismatch = "ClaudeCodeInitMismatch";
    public const string ToolOutsideAllowlist = "ClaudeCodeToolOutsideAllowlist";
    public const string ProtocolViolation = "ClaudeCodeProtocolViolation";
    public const string OutputLimitExceeded = "ClaudeCodeOutputLimitExceeded";
    public const string StreamIncomplete = "ClaudeCodeStreamIncomplete";
    public const string ProcessFailed = "ClaudeCodeProcessFailed";
    public const string SessionNotFound = "ClaudeCodeSessionNotFound";
    public const string MaxTurnsReached = "ClaudeCodeMaxTurnsReached";
    public const string AuthenticationFailed = "ClaudeCodeAuthenticationFailed";
    public const string RateLimited = "ClaudeCodeRateLimited";
    public const string ProviderUnavailable = "ClaudeCodeProviderUnavailable";
    public const string RequestRejected = "ClaudeCodeRequestRejected";
    public const string ExecutionError = "ClaudeCodeExecutionError";
    public const string TurnTimeout = "TurnTimeout";
    public const string ProviderFailure = "ProviderFailure";

    /// <summary>O turno chegou sem <c>AgentTurnRequest.Plan</c>: nada é executado (o adapter não inventa política).</summary>
    public const string TurnPlanMissing = "ClaudeCodeTurnPlanMissing";

    /// <summary>O plano do turno está bloqueado (sem consentimento ou permissões inválidas): nenhum processo.</summary>
    public const string TurnBlocked = "ClaudeCodeTurnBlocked";

    /// <summary>
    /// Plano incoerente ou que alargaria a allowlist (ferramenta nativa fora de Read/Glob/Grep, tool do produto
    /// desconhecida, regra com caractere de controle, confirmação sem ferramenta de aprovação, permissões ausentes).
    /// </summary>
    public const string TurnPlanInvalid = "ClaudeCodeTurnPlanInvalid";

    /// <summary>Prompt de sistema ausente, grande demais (&gt; 4096) ou com caractere não permitido em argv.</summary>
    public const string SystemPromptInvalid = "ClaudeCodeSystemPromptInvalid";

    /// <summary>
    /// O plano expõe tools do produto, mas o canal MCP da sessão não ficou pronto (plataforma, broker, proxy ausente,
    /// política). Falha visível, sem processo; nunca roda o turno sem as tools pedidas.
    /// </summary>
    public const string ProductToolsUnavailable = "ClaudeCodeProductToolsUnavailable";

    /// <summary>Aviso (não erro): a sessão persistida não existe mais na CLI; o turno continuou numa sessão nova.</summary>
    public const string ResumeSessionNotFoundNotice = "ClaudeCodeResumeSessionNotFound";

    /// <summary>Aviso (não erro): o ID persistido não é um GUID válido; a conversa continua numa sessão nova.</summary>
    public const string ResumeSessionInvalidNotice = "ClaudeCodeResumeSessionInvalid";

    /// <summary>Código de <c>ToolFailed</c> para ferramenta nativa de leitura que terminou com erro ou foi negada.</summary>
    public const string NativeToolFailed = "NativeToolFailed";

    /// <summary>Códigos que a sessão declara ao runtime (<c>IAgentSession.ProviderErrorCodes</c>) para chegarem à UI.</summary>
    public static IReadOnlyList<string> TurnErrorCodes { get; } =
    [
        EmptyMessage, InputTooLarge, ExecutableUnavailable, NotLoggedIn, NonSubscriptionAuthentication, BlockedEnvironment,
        AuthStatusUnavailable, AuthenticationChanged, StartFailed, InitMismatch, ToolOutsideAllowlist, ProtocolViolation, OutputLimitExceeded,
        StreamIncomplete, ProcessFailed, SessionNotFound, MaxTurnsReached, AuthenticationFailed, RateLimited,
        ProviderUnavailable, RequestRejected, ExecutionError, TurnTimeout, ProviderFailure, TurnPlanMissing, TurnBlocked,
        TurnPlanInvalid, SystemPromptInvalid, ProductToolsUnavailable,
    ];
}
