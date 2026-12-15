namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>Historical flags retained for compatibility. They cannot release a removed tool.</summary>
[Flags]
public enum AgentWriteToolRelease
{
    None = 0,
    InsertOne = 1,
    UpdateOne = 2,
    DeleteOne = 4,
    CreateIndex = 8,
    DropIndex = 16
}
