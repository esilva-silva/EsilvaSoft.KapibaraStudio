using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Application.Agents;

internal static class AgentToolValidation
{
    internal const int MaximumInputBytes = 64 * 1024;

    internal const string PermissionDenied = "PermissionDenied";
    internal const string InvalidArguments = "InvalidArguments";

    internal const string UnknownTool = "UnknownTool";
    internal const string ResultTooLarge = "ResultTooLarge";

    internal const int MaximumOutputBytes = 256 * 1024;

    internal static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    internal static readonly JsonSerializerOptions SessionSerializerOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    internal static int Utf8ByteCount(string value) => Encoding.UTF8.GetByteCount(value);

    internal static bool IsConsentSatisfied(string providerId, AgentProviderPermissions permissions) =>
        providerId == "local" || permissions.HasExternalDestinationConsent;

    internal static bool IsCompleteInvocationContext(AgentInvocationContext? context) =>
        context is not null && context.SessionId is { } sessionId && sessionId != Guid.Empty &&
        context.TurnId is { } turnId && turnId != Guid.Empty;

    internal static bool IsValidDestination(AgentOutputDestination destination, AgentInvocationContext context) =>
        Enum.IsDefined(destination.Kind) &&
        (destination.Kind == AgentOutputDestinationKind.Local && destination.ProviderId is null ||
         destination.IsExternal &&
         IsSafeAuditExternalIdentifier(destination.ProviderId) &&
         string.Equals(destination.ProviderId, context.ProviderId, StringComparison.Ordinal));

    private static bool IsSafeAuditExternalIdentifier(string? value) =>
        value is { Length: > 0 and <= 64 } &&
        (char.IsAsciiLetterLower(value[0]) || char.IsAsciiDigit(value[0])) &&
        value.All(c => char.IsAsciiLetterLower(c) || char.IsAsciiDigit(c) || c is '_' or '.' or '-');

    internal static bool IsClosedEmptyObject(string? json)
    {
        if (json is null || Encoding.UTF8.GetByteCount(json) > MaximumInputBytes) return false;
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 8 });
            return document.RootElement.ValueKind == JsonValueKind.Object && !document.RootElement.EnumerateObject().Any();
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
