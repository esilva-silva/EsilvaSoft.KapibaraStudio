using System.Text;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

public enum ClaudeCodeInstallationState
{
    Found,

    /// <summary>Nenhum executável nativo no caminho configurado, no PATH ou nos locais conhecidos.</summary>
    NotFound,

    /// <summary>Só há shim/script (<c>.cmd</c>, <c>.bat</c>, <c>.ps1</c>, script com shebang) ou arquivo não nativo.</summary>
    UnsupportedExecutable,

    VersionTooLow,
    VersionUnreadable,
    ProbeTimedOut,
    ProbeFailed,
}
