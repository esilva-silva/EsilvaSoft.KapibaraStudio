using System.Security.Cryptography;
using System.Text;

namespace EsilvaSoft.KapibaraStudio.Application.Agents.Broker;


/// <summary>Non-secret identity and paths supplied by the OS adapter, or by a controlled test double.</summary>
public sealed record AgentBrokerEndpointIdentity(bool IsWindows, string? WindowsUserSid = null,
    string? RuntimeDirectory = null, string? HomeDirectory = null);
