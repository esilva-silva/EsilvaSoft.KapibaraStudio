using EsilvaSoft.KapibaraStudio.Application.Agents;
namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;


/// <summary>Área protegida envolvida numa recusa.</summary>
public enum ClaudeCodeProtectedArea
{
    None,

    /// <summary>Diretório de dados do app (inclui o LiteDB, modelos e exports).</summary>
    AppData,

    /// <summary>Arquivo LiteDB do app.</summary>
    Database,

    /// <summary><c>~/.claude</c> (configuração, transcripts e credencial do próprio Claude Code).</summary>
    ClaudeConfig,

    /// <summary><c>~/.ssh</c>.</summary>
    SshKeys,
}
