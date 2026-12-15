using System.Text.Json.Serialization;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal sealed record ProposalReceipt(
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("proposalId")] Guid ProposalId,
    [property: JsonPropertyName("added")] int Added,
    [property: JsonPropertyName("removed")] int Removed,
    [property: JsonPropertyName("hunks")] int Hunks);
