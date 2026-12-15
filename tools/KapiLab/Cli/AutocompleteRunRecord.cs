using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.AiContext;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Cli;

internal sealed record AutocompleteRunRecord(string Schema, string Id, string Type, string Outcome, string? Suggestion,
    string? SuggestionSha256, int? SuggestionCharacters, string? RawSha256, int? RawCharacters, string? RawText,
    double ObservedMilliseconds, double? RuntimeTimeToFirstTokenMilliseconds, double? RuntimeTokensPerSecond,
    string? Provider, string? Device, bool UsedFallback, string? IdeCommit, string GenAiVersion);
