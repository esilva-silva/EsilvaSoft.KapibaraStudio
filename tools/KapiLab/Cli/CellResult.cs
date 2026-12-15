using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Cli;
internal sealed record CellResult(string Id, string Package, string Hardware, string? Ep, string Scenario,
    string Status, int? ExitCode, long DurationMs, string Output);
