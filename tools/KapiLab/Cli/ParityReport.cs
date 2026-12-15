using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Cli;
internal sealed record ParityReport(string Schema, string Level, string Status, int ExpectedCount, int ActualCount,
    int? DifferenceCount, double? Observed, double? Tolerance, string? Path, string? ToleranceSchema,
    string? ToleranceVersion, string ObservationsSha256, string? ToleranceSha256);
