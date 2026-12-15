using System.Diagnostics;
using System.ComponentModel;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed record ProcessMatrixCaseResult(string Id, string Status, int? ExitCode, long DurationMs);
