using EsilvaSoft.KapibaraStudio.Application.Agents;
namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;


/// <summary>
/// Pasta de trabalho efetiva que uma nova sessão usaria para uma pasta candidata, sem efeito colateral: nada é criado,
/// nenhum processo é iniciado e nenhum conteúdo de arquivo é lido (só existência/links da candidata são verificados).
/// <see cref="Directory"/> é a candidata aceita (links resolvidos) ou a pasta dedicada vazia do app, que pode ainda não
/// existir (é criada só ao abrir a sessão). <see cref="DedicatedDirectoryUsable"/> é falso quando a própria pasta
/// dedicada configurada está em área protegida: nesse caso a sessão não abre (<c>InvalidConfiguration</c>).
/// </summary>
public sealed record ClaudeCodeWorkingDirectoryPreview(
    string Directory,
    ClaudeCodeWorkingDirectoryKind Kind,
    ClaudeCodeWorkspaceRejection Rejection,
    ClaudeCodeProtectedArea ProtectedArea = ClaudeCodeProtectedArea.None,
    ClaudeCodeProtectedRelation Relation = ClaudeCodeProtectedRelation.None,
    bool DedicatedDirectoryUsable = true)
{
    /// <summary>Com pasta dedicada, toda leitura nativa é <c>ask</c> (negada sem ferramenta de aprovação).</summary>
    public bool ReadsRequireApproval => Kind == ClaudeCodeWorkingDirectoryKind.Dedicated;
}
