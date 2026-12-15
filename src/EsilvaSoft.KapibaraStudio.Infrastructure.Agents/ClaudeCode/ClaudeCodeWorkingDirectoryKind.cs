using System.Globalization;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

/// <summary>Onde o turno roda: pasta de workspace do usuário ou pasta dedicada vazia do app.</summary>
public enum ClaudeCodeWorkingDirectoryKind
{
    /// <summary>Pasta dedicada vazia; toda leitura é <c>ask</c> e, sem ferramenta de aprovação, é negada.</summary>
    Dedicated,

    /// <summary>Pasta de workspace do usuário; Read/Glob/Grep dentro dela não pedem aprovação (ADR-054 revisada).</summary>
    Workspace,
}
