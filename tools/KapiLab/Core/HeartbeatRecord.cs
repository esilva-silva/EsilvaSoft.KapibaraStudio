using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record HeartbeatRecord(string Schema, string Owner, string RunId, int ProcessId, DateTimeOffset UpdatedAtUtc);
