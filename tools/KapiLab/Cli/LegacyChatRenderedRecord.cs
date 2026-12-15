using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Cli;

internal sealed record LegacyChatRenderedRecord(string Schema, string Id, string Contract, string RequestPrefixSha256,
    string RequestSuffixSha256, int RequestPrefixCharacters, int RequestSuffixCharacters, int ContextTokens,
    int MaximumTokens, bool RequireFullContext, double Temperature, string? AuthorizedContextSha256,
    int? AuthorizedContextCharacters);
