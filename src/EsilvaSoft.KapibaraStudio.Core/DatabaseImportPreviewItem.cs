namespace EsilvaSoft.KapibaraStudio.Core;

/// <summary>One manifest namespace and its read-only collision state at preview time.</summary>
public sealed record DatabaseImportPreviewItem(
    DatabaseImportObjectKind Kind,
    string Namespace,
    long DocumentCount,
    bool DestinationNamespaceExists);
