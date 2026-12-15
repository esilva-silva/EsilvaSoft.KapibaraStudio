using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;


/// <summary>Typed reason an attachment was refused. Codes are safe to show; they never embed paths or content.</summary>
public enum AgentAttachmentError
{
    ConsentMissing,
    NotPermitted,
    NoWorkspace,
    NoActiveFile,
    NoTabMetadata,
    InvalidPath,

    /// <summary>Not strictly inside the workspace, or reached through a link/junction.</summary>
    OutsideWorkspace,
    Excluded,
    InvalidExclusion,
    NotFound,
    FileTooLarge,
    MessageTooLarge,

    /// <summary>Binary, invalid UTF-8/UTF-16 or containing an unpaired surrogate.</summary>
    NotText,
    Unreadable,
    RedactionFailed,

    /// <summary>The permissions are malformed (<see cref="AgentProviderPermissions.IsWellFormed"/>); nothing resolves.</summary>
    InvalidPermissions,

    /// <summary>A path segment is an alias (NTFS stream, 8.3 short name, trailing dot/space).</summary>
    UnsafePath,
}
