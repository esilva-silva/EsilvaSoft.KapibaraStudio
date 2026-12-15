using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal static class WorkspaceTransferTools
{
    private static string T(string key) => LocalizationViewModel.Current.Resolve(key);
    private static string F(string key, params object?[] arguments) => LocalizationViewModel.Current.Format(key, arguments);

    private static readonly JsonSerializerOptions StandaloneMappingOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    internal static TransferImportSchema BuildStandaloneSchema(string mapping, bool useCsv, bool useJsonArray, string parameterName)
    {
        if (!useCsv)
            return new TransferImportSchema(useJsonArray ? TransferImportFormat.JsonArray : TransferImportFormat.Ndjson);
        try
        {
            var columns = JsonSerializer.Deserialize<TransferColumnMapping[]>(mapping, StandaloneMappingOptions);
            return new TransferImportSchema(TransferImportFormat.Csv, columns).Validate();
        }
        catch (Exception exception) when (exception is JsonException or ArgumentException)
        {
            throw new ArgumentException(T("standaloneMappingInvalid"), parameterName);
        }
    }

    internal static string FormatStandalonePreview(TransferDocumentPreview preview, string source, string database, string collection,
        bool useCsv, bool useJsonArray, DatabaseImportDuplicatePolicy policy) =>
        F("standalonePreviewHeader", source, database, collection,
            useCsv ? "CSV" : useJsonArray ? "JSON array" : "NDJSON", policy == DatabaseImportDuplicatePolicy.Upsert ? T("importPolicyUpsert") : T("importPolicyReject"),
            preview.SampledRows, preview.HasMoreRows ? T("standalonePreviewMore") : string.Empty)
            + Environment.NewLine
            + string.Join(Environment.NewLine, preview.Fields.Select(field =>
                field.SourceColumn is null ? $"{field.Name}: {field.Type}" : $"{field.SourceColumn} → {field.Name}: {field.Type}"));

    internal static string FormatDefinitionRestoreReport(DatabaseDefinitionRestoreReport report)
    {
        report.Validate();
        var restored = report.Items.Count(item => item.Status == DatabaseDefinitionRestoreStatus.Restored);
        var omitted = report.Items.Count(item => item.Status == DatabaseDefinitionRestoreStatus.Omitted);
        var failed = report.Items.Count(item => item.Status == DatabaseDefinitionRestoreStatus.Failed);
        var blocked = report.Items.Count(item => item.Status == DatabaseDefinitionRestoreStatus.Blocked);
        var byId = report.Items.ToDictionary(item => item.Id, StringComparer.Ordinal);
        var lines = report.Items.Select(item =>
        {
            var dependencies = item.DependsOn.Count == 0 ? string.Empty
                : " — " + F("definitionDependsOn", string.Join(", ", item.DependsOn.Select(id =>
                    T($"definitionKind{byId[id].Kind}") + ": " + SafeDefinitionLabel(byId[id].Target))));
            var failure = item.ErrorCode is null ? string.Empty
                : " — " + T(item.ErrorCode is "NotApplied" or "DefinitionConflict" or "CreateOutcomeUnknown"
                    or "DefinitionPreflightRejected" or "RestoreAborted"
                    ? "definitionError" + item.ErrorCode : "definitionErrorGeneric");
            return $"{T($"definitionKind{item.Kind}")}: {SafeDefinitionLabel(item.Target)} — "
                + T($"definitionStatus{item.Status}") + " — " + T($"definitionCollision{item.Collision}")
                + dependencies + failure;
        });
        return F("databaseDefinitionRestoreSummary", restored, omitted, failed, blocked)
            + Environment.NewLine + string.Join(Environment.NewLine, lines);
    }

    internal static string FormatDefinitionImportPreview(DatabaseDefinitionImportPreview preview)
    {
        var lines = preview.Items.Select(item =>
        {
            var target = SafeDefinitionLabel(item.Target);
            if (item.Name is not null) target += " / " + SafeDefinitionLabel(item.Name);
            var dependencies = item.DependsOn.Count == 0 ? string.Empty
                : " — " + F("definitionDependsOn", string.Join(", ", item.DependsOn.Select(SafeDefinitionLabel)));
            return $"{T($"definitionKind{item.Kind}")}: {target} — "
                + T($"definitionPlanned{item.Status}") + " — " + T($"definitionCollision{item.Collision}")
                + dependencies;
        });
        return T("definitionPreviewNote") + Environment.NewLine + string.Join(Environment.NewLine, lines);
    }

    internal static string FormatDatabaseImportPreview(DatabaseImportPreview plan, string sourceDirectory)
    {
        var policy = plan.DuplicatePolicy == DatabaseImportDuplicatePolicy.Upsert
            ? T("importPolicyUpsert") : T("importPolicyReject");
        var definitions = plan.RestoreDefinitions ? T("restoreDefinitionsYes") : T("restoreDefinitionsNo");
        var existing = plan.DestinationNamespaces.Count == 0
            ? T("databaseImportNoNamespaces")
            : string.Join(", ", plan.DestinationNamespaces.Select(SafeDefinitionLabel));
        var lines = plan.Items.Select(item =>
        {
            var collision = plan.DuplicatePolicy == DatabaseImportDuplicatePolicy.Upsert
                && item.Kind == DatabaseImportObjectKind.Collection
                && item.DestinationNamespaceExists
                    ? T("databaseImportUpsertItem")
                    : T(item.DestinationNamespaceExists ? "definitionCollisionConflicting" : "definitionCollisionNone");
            return F("databaseImportPlanItem",
                T(item.Kind == DatabaseImportObjectKind.Collection ? "databaseImportCollection" : "databaseImportView"),
                SafeDefinitionLabel(item.Namespace), item.DocumentCount, collision);
        });
        var destinationState = plan.DestinationIsEmpty
            ? T("databaseImportTargetEmpty")
            : plan.RestoreDefinitions
                ? T("databaseImportTargetDefinitionsBlocked")
                : plan.CanImport
                    ? T("databaseImportTargetUpsertCompatible")
                    : plan.DuplicatePolicy == DatabaseImportDuplicatePolicy.Upsert
                        ? T("databaseImportTargetUpsertBlocked")
                        : T("databaseImportTargetNotEmpty");
        return F("databaseImportPreview", SafeDefinitionLabel(sourceDirectory),
            SafeDefinitionLabel(plan.TargetDatabase), policy, definitions)
            + Environment.NewLine
            + F("databaseImportPlanTotals", plan.Items.Count, plan.TotalDocuments)
            + Environment.NewLine
            + F("databaseImportDestinationState", destinationState, existing)
            + Environment.NewLine
            + T("definitionPreviewNote")
            + (plan.Items.Count == 0 ? string.Empty : Environment.NewLine + string.Join(Environment.NewLine, lines))
            + (plan.DuplicatePolicy == DatabaseImportDuplicatePolicy.Upsert
                ? Environment.NewLine + T("databaseImportUpsertNote") : string.Empty);
    }

    private static string SafeDefinitionLabel(string value)
    {
        var printable = new string(value.Where(character => !char.IsControl(character) &&
            character is not '\u2028' and not '\u2029').Take(100).ToArray());
        return value.Length > 100 ? printable + "…" : printable;
    }

    internal static string FormatPackageProgress(DatabaseImportProgress progress)
    {
        var stage = progress.Stage switch
        {
            DatabaseImportStage.Validating => T("importStageValidating"),
            DatabaseImportStage.SourceValidationFailed => T("importStageSourceValidationFailed"),
            DatabaseImportStage.CreatingCollections => T("importStageCreating"),
            DatabaseImportStage.ImportingDocuments => T("importStageWriting"),
            DatabaseImportStage.CreatingViews => T("importStageViews"),
            DatabaseImportStage.CleaningUp => T("importStageCleanup"),
            DatabaseImportStage.Completed => T("importStageCompleted"),
            DatabaseImportStage.Failed when progress.OutcomeMayBePartial => T("importStageFailedPartial"),
            _ => T("importStageFailed")
        };
        return F("databaseImportProgress", stage, progress.CompletedCollections,
            progress.TotalCollections, progress.ProcessedDocuments, progress.TotalDocuments,
            progress.InsertedDocuments, progress.ModifiedDocuments, progress.IgnoredDocuments,
            progress.FailedDocuments,
            string.IsNullOrWhiteSpace(progress.CurrentCollection) ? string.Empty : Environment.NewLine + progress.CurrentCollection);
    }

    internal static string FormatStandaloneProgress(DatabaseImportProgress progress)
    {
        var stage = progress.Stage switch
        {
            DatabaseImportStage.Validating => T("importStageValidating"),
            DatabaseImportStage.CreatingCollections => T("importStageCreating"),
            DatabaseImportStage.ImportingDocuments => T("importStageWriting"),
            DatabaseImportStage.CleaningUp => T("importStageCleanup"),
            DatabaseImportStage.Completed => T("importStageCompleted"),
            DatabaseImportStage.Failed when progress.OutcomeMayBePartial => T("importStageFailedPartial"),
            _ => T("importStageFailed")
        };
        return F("standaloneProgress", stage,
            progress.ProcessedDocuments, progress.TotalDocuments,
            progress.InsertedDocuments, progress.ModifiedDocuments, progress.FailedDocuments);
    }

    internal static (string Text, double Value) FormatExportProgress(DatabaseExportProgress progress)
    {
        var stage = progress.Stage == DatabaseExportStage.Completed ? T("exportStageCompleted") : T("exportStageRunning");
        var text = F("databaseExportProgress", stage, progress.CompletedCollections,
            progress.TotalCollections, progress.CurrentCollection ?? string.Empty,
            progress.CurrentCollectionDocuments, progress.TotalDocuments);
        var value = progress.TotalCollections == 0 ? 100
            : Math.Clamp(progress.CompletedCollections * 100d / progress.TotalCollections, 0, 100);
        return (text, value);
    }
}
