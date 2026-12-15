using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed record NpuInventoryDevice(string Kind, string Provider, string Name, bool IsAvailable,
    long? MemoryBytes, string? Reason);
