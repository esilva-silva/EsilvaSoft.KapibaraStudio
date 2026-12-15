using EsilvaSoft.KapibaraStudio.Application.Agents;
namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

/// <summary>Por que a pasta candidata não virou o cwd (a pasta dedicada vazia é usada no lugar).</summary>
public enum ClaudeCodeWorkspaceRejection
{
    /// <summary>A candidata foi aceita (<see cref="ClaudeCodeWorkingDirectoryKind.Workspace"/>).</summary>
    None,

    /// <summary>Nenhuma pasta de workspace definida no painel "Arquivos".</summary>
    NotProvided,

    /// <summary>Caminho relativo, vazio ou com caractere de controle.</summary>
    InvalidPath,

    NotFound,

    /// <summary>A pasta (ou o destino do link) não pôde ser verificada por permissão/E/S.</summary>
    Unreadable,

    /// <summary>Raiz de um volume (ex.: <c>C:\</c>, <c>/</c>).</summary>
    VolumeRoot,

    /// <summary>O perfil inteiro do usuário.</summary>
    UserProfile,

    /// <summary>A pasta é, contém ou está dentro de uma área protegida (<see cref="ClaudeCodeWorkingDirectoryPreview.ProtectedArea"/>).</summary>
    ProtectedArea,
}
