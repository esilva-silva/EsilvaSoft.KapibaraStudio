namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed record ParityResult(string Level, string Status, int ExpectedCount, int ActualCount,
    int? DifferenceCount, double? Observed, double? Tolerance, string? Path);
