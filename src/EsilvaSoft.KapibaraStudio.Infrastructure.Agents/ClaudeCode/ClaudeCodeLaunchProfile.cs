using System.Globalization;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;


/// <summary>Configuração de execução fixada na criação da sessão (cwd, regras e argv globais).</summary>
internal sealed record ClaudeCodeLaunchProfile(
    string ExecutablePath,
    ClaudeCodeVersion Version,
    string WorkingDirectory,
    ClaudeCodeWorkingDirectoryKind WorkingDirectoryKind,
    string SettingsJson,
    string Model)
{
    /// <summary>Authentication/costing method explicitly observed from the CLI when this session was created.</summary>
    public ClaudeCodeAuthStatus? EffectiveAuthentication { get; init; }

    /// <summary>
    /// Regras <c>deny</c> fixas do app (diretório de dados, LiteDB, <c>~/.claude</c>, <c>~/.ssh</c>), somadas às do plano
    /// em cada turno. <see cref="SettingsJson"/> é a forma sem plano (consultas de estado); o turno usa a do plano.
    /// </summary>
    public IReadOnlyList<string> FixedDenyRules { get; init; } = [];

    /// <summary>
    /// Flags globais compartilhadas pelo <c>auth status</c> preventivo e pelo turno: são as que alteram a
    /// autenticação observada (spike: <c>auth status</c> reflete <c>--settings</c>/<c>--setting-sources</c>).
    /// </summary>
    public IReadOnlyList<string> GlobalArguments => ["--setting-sources", "user", "--settings", SettingsJson];
}
