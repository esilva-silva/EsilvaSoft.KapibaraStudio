using EsilvaSoft.KapibaraStudio.Core.Agents;
using MongoDB.Driver;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

internal interface DependencySignatureExample
{
    Task<IReadOnlyList<AgentSessionId[]>> AllowedCoreValues();
    Task<IReadOnlyList<IReadOnlyDictionary<string, IMongoClient[][]>>> HiddenDriver();
    Task<IReadOnlyList<IReadOnlyDictionary<string, OpenAI.OpenAIClient[]>>> HiddenProvider();
    void SdkConstraint<T>() where T : IMongoClient, IComparable<T>;
}
