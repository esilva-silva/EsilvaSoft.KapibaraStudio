using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Cli;
internal sealed record ParityObservation(string Schema, IReadOnlyList<int>? TokenIds = null,
    string? PromptUtf8Base64 = null, IReadOnlyList<double>? Logits = null);
