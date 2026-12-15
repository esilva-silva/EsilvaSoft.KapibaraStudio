namespace EsilvaSoft.KapibaraStudio.Core.Agents;

/// <summary>Safe local detail for the stable InvalidToolCallFormat error code.</summary>
[System.Text.Json.Serialization.JsonConverter(typeof(System.Text.Json.Serialization.JsonStringEnumConverter<LocalToolCallRejection>))]
public enum LocalToolCallRejection
{
    InvalidEnvelope,
    OutsideTurnPlan,
    CallLimit,
}
