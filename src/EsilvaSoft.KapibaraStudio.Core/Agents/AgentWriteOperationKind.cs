namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>Unitary write operations of lote 10. Each one is released separately by the registry exposure.</summary>
public enum AgentWriteOperationKind
{
    InsertOne = 1,
    UpdateOne = 2,
    DeleteOne = 3,
    CreateIndex = 4,
    DropIndex = 5,
}
