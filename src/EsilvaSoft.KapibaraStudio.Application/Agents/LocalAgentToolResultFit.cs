namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal enum LocalAgentToolResultFit
{
    /// <summary>The data fits the budget and is returned unchanged.</summary>
    Unchanged,
    /// <summary>Whole items or diagnostic text were removed; the JSON stays valid and flags the cut.</summary>
    Reduced,
    /// <summary>The data is a JSON object that cannot be reduced into the budget without misleading the model.</summary>
    TooLarge,
    /// <summary>The data is not a JSON object; the caller bounds it as plain text.</summary>
    NotJsonObject,
}
