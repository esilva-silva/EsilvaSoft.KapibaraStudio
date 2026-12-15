namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;


public enum AgentCliProtectedRelation
{
    None,

    /// <summary>The candidate is the protected area or lies inside it.</summary>
    SameOrInside,

    /// <summary>The candidate contains the protected area.</summary>
    Contains,
}
