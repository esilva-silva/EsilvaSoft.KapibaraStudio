namespace EsilvaSoft.KapibaraStudio.Core;

public sealed record TransferColumnMapping(
    string SourceColumn,
    string TargetField,
    TransferFieldType Type,
    bool EmptyAsNull = false);
