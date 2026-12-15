using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed record GpuModelLoadLockOwner(
    string Owner,
    string RunId,
    int ProcessId,
    DateTimeOffset AcquiredAtUtc);
