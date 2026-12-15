using EsilvaSoft.KapibaraStudio.Application.Agents;
namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;


/// <summary>Relação entre a pasta candidata e a área protegida que causou a recusa.</summary>
public enum ClaudeCodeProtectedRelation
{
    None,

    /// <summary>A candidata é a própria área ou fica dentro dela.</summary>
    SameOrInside,

    /// <summary>A candidata contém a área (ex.: a pasta pai do diretório de dados).</summary>
    Contains,
}
