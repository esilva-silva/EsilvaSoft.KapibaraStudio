using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.Anthropic;

/// <summary>
/// Configuração do provider Claude por API Key. Contém apenas a referência opaca do cofre (nunca a chave), a lista
/// de modelos permitidos e os limites. IDs de modelo são configuração, não domínio: nada fora deste adapter depende
/// de um modelo comercial específico.
/// </summary>
public sealed record ClaudeAgentProviderOptions
{
    /// <summary>
    /// IDs de modelo validados contra a referência oficial da Claude API consultada em 24/09/2026 (tabela de
    /// modelos atuais). A disponibilidade real depende da conta: um 404 torna o modelo indisponível na sessão.
    /// </summary>
    public static IReadOnlyList<string> DefaultModelIds { get; } = ["claude-opus-5", "claude-sonnet-5", "claude-haiku-4-5"];

    public const string DefaultModelId = "claude-opus-5";

    /// <summary>Referência da API Key no <c>ISecretStore</c>. Null: provider indisponível (<c>NotConfigured</c>).</summary>
    public SecretReference? ApiKeyReference { get; init; }

    public IReadOnlyList<string> AllowedModelIds { get; init; } = DefaultModelIds;

    /// <summary>Modelo usado quando a sessão não escolhe um; precisa estar em <see cref="AllowedModelIds"/>.</summary>
    public string? DefaultModel { get; init; } = DefaultModelId;

    /// <summary>Endpoint oficial. Alterável apenas por composição confiável (testes offline); nunca por variável de ambiente.</summary>
    public Uri BaseUrl { get; init; } = new("https://api.anthropic.com");

    public ClaudeAgentBudget Budget { get; init; } = ClaudeAgentBudget.Default;

    internal void Validate()
    {
        if (AllowedModelIds is null || AllowedModelIds.Count == 0 || AllowedModelIds.Any(static id => !IsValidModelId(id)) ||
            AllowedModelIds.Distinct(StringComparer.Ordinal).Count() != AllowedModelIds.Count)
        {
            throw new ArgumentException("A lista de modelos Claude permitidos é inválida.", nameof(AllowedModelIds));
        }

        if (DefaultModel is not null && !AllowedModelIds.Contains(DefaultModel, StringComparer.Ordinal))
        {
            throw new ArgumentException("O modelo padrão precisa estar na lista permitida.", nameof(DefaultModel));
        }

        if (BaseUrl is null || !BaseUrl.IsAbsoluteUri || (BaseUrl.Scheme != Uri.UriSchemeHttps && !BaseUrl.IsLoopback) ||
            !string.IsNullOrEmpty(BaseUrl.UserInfo) || !string.IsNullOrEmpty(BaseUrl.Query))
        {
            throw new ArgumentException("O endpoint da Claude API precisa ser HTTPS, sem credenciais ou query.", nameof(BaseUrl));
        }

        ArgumentNullException.ThrowIfNull(Budget);
        Budget.Validate();
    }

    internal static bool IsValidModelId(string? id) =>
        !string.IsNullOrWhiteSpace(id) && id.Length <= 128 &&
        id.All(static c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.' or '_' or ':' or '@');
}
