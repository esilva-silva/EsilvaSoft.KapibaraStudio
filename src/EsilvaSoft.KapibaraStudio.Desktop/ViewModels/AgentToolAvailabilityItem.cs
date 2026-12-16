namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>
/// Effective availability of one tool in Agent mode, computed by <c>AgentModePolicy</c> from the permissions being
/// edited. Availability is stated by text (and an icon), never by color alone.
/// </summary>
public sealed record AgentToolAvailabilityItem(string Name, bool IsAvailable, string StatusText, string Detail)
{
    public string AccessibleName => $"{Name}: {StatusText}. {Detail}";
}
