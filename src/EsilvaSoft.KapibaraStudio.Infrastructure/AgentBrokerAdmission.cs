namespace EsilvaSoft.KapibaraStudio.Infrastructure;

/// <summary>Result of the broker's pre-registry admission of one MCP call.</summary>
internal enum AgentBrokerAdmission
{
    Admitted,

    /// <summary>The channel's token bucket is empty: answered <c>RateLimited</c>, nothing audited or dispatched.</summary>
    RateLimited,

    /// <summary>The channel already has its registry session slots in flight: answered <c>Busy</c> before the registry.</summary>
    Busy
}
