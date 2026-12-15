using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>Last known permissions of one provider (never replaced by defaults after a read failure).</summary>
internal sealed class PermissionsSlot
{
    public AgentProviderPermissions? Value { get; set; }

    public AgentPersistenceStatus? Failure { get; set; }

    public string? ErrorCode { get; set; }

    public Task? Loading { get; set; }
}
