using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

/// <summary>Catalog limited to a single explicit synthetic policy input; it never represents a live grant.</summary>
public static class AgentToolCatalogPlanSnapshot
{
    public const string InputSchema = "kapilab-agent-catalog-plan-input-v1";
    public const string OutputSchema = "kapilab-agent-catalog-plan-v1";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = false,
    };

    static AgentToolCatalogPlanSnapshot() => JsonOptions.Converters.Add(new JsonStringEnumConverter());

    public static AgentToolCatalogPlanInput? ParseInput(string json)
    {
        using (var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 32 }))
            JsonContractValidation.RequireUniqueProperties(document.RootElement);
        try
        {
            var input = JsonSerializer.Deserialize<AgentToolCatalogPlanInput>(json, JsonOptions);
            return input is not null && Validate(input) ? input : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static AgentToolCatalogPlanData Export(IAgentToolRegistry registry, string providerId, AgentToolCatalogPlanInput input)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerId);
        ArgumentNullException.ThrowIfNull(input);
        if (!Validate(input) || !string.Equals(input.Case.Permissions.ProviderId, providerId, StringComparison.Ordinal))
            throw new InvalidDataException("Plano sintético inválido ou provider divergente.");

        var item = input.Case;
        var plan = AgentModePolicy.Plan(item.Mode, item.Permissions,
            new AgentPlatformFacts(item.HasWorkspaceFolder!.Value, item.ProductToolsAvailable!.Value, item.NativeToolsAvailable!.Value),
            item.RequireExternalDestinationConsent);
        var permitted = plan.ProductTools.ToHashSet(StringComparer.Ordinal);
        // Registry discovery remains the authority for provider exposure. The plan can only narrow this set.
        var tools = registry.GetInProcessDescriptors(providerId)
            .Where(descriptor => permitted.Contains(descriptor.Name))
            .OrderBy(static descriptor => descriptor.Name, StringComparer.Ordinal)
            .Select(descriptor =>
            {
                var inputSchema = registry.GetInProcessInputSchemaJson(providerId, descriptor.Name);
                var outputSchema = registry.GetInProcessOutputSchemaJson(providerId, descriptor.Name);
                return new AgentToolCatalogPlanTool(descriptor.Name, descriptor.Version, descriptor.Risk.ToString(),
                    descriptor.RequiredPermissions.Select(static permission => permission.ToString()).ToArray(),
                    AgentToolExposure.StageOf(descriptor.Name)?.ToString(), AgentToolRegistry.IsSessionTool(descriptor.Name),
                    AgentProductToolNames.CategoryOf(descriptor.Name).ToString(),
                    AgentToolOutputScopes.For(descriptor.Name)?.ToString(), inputSchema, outputSchema,
                    Hash(inputSchema), Hash(outputSchema));
            }).ToArray();

        var body = new AgentToolCatalogPlanSnapshotContent(OutputSchema, "synthetic-policy-input", true, false, false, false,
            providerId, item.Id, item.Mode.ToString(), plan.IsBlocked ? plan.BlockReason.ToString() : null,
            plan.ProductTools.ToArray(), plan.AllowedConnectionIds is null ? "all" : "selected",
            plan.AllowedConnectionIds?.Count ?? 0, tools);
        return new AgentToolCatalogPlanData(body.Schema, body.EvidenceKind, body.Synthetic, body.Complete, body.ToolInvocationPerformed,
            body.GrantsVerified, body.ProviderId, body.PlanId, body.Mode, body.BlockReason, body.PlannedProductTools,
            body.AllowedConnectionScope, body.AllowedConnectionCount, body.Tools,
            Hash(JsonSerializer.Serialize(body, JsonOptions))!);
    }

    public static string Serialize(AgentToolCatalogPlanData snapshot) => JsonSerializer.Serialize(snapshot, JsonOptions);
    public static string Serialize(AgentToolCatalogPlanInput input) => JsonSerializer.Serialize(input, JsonOptions);

    private static bool Validate(AgentToolCatalogPlanInput input) => input.Schema == InputSchema && input.Case is not null &&
        IsValidId(input.Case.Id) && Enum.IsDefined(input.Case.Mode) && input.Case.Permissions is not null &&
        input.Case.Permissions.IsWellFormed && input.Case.HasWorkspaceFolder is not null &&
        input.Case.ProductToolsAvailable is not null && input.Case.NativeToolsAvailable is not null;

    private static bool IsValidId(string? value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 80 &&
        value.All(static c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');

    private static string? Hash(string? value) => value is null ? null : Convert.ToHexString(
        SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

}
