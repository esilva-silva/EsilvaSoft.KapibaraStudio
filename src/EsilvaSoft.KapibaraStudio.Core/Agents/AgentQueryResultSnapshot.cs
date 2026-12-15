using System.Collections.ObjectModel;

namespace EsilvaSoft.KapibaraStudio.Core.Agents;

public sealed class AgentQueryResultSnapshot
{
    public AgentQueryResultSnapshot(AgentQueryOrigin origin, IEnumerable<string> valuesEjson, bool isTruncated)
    {
        Origin = origin;
        ValuesEjson = Array.AsReadOnly(valuesEjson.ToArray());
        IsTruncated = isTruncated;
    }

    public AgentQueryOrigin Origin { get; }
    public ReadOnlyCollection<string> ValuesEjson { get; }
    public bool IsTruncated { get; }
    public override string ToString() => nameof(AgentQueryResultSnapshot);
}
