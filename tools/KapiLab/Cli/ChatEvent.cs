using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Cli;

internal sealed record ChatEvent(string Schema, string Id, string Kind, int? Sequence, string? Text, int? TokenId,
    int? GeneratedTokens, bool? IsComplete, double? ElapsedMilliseconds, double? TimeToFirstTokenMilliseconds,
    string? Provider, bool? UsedCpuFallback, int? ContextWindowTokens, int? MaximumCompletionTokens, string? Error);
