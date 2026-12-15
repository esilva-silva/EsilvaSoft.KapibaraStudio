using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.SyntaxHighlighting;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;
internal sealed record Symbol(string Id, string Kind, string Name, string Category, string[] Dialects, string Detail,
    string? ValueShape, string[] Parameters, string? Returns, string? Snippet, string[] ApplicableTypes, string? Since, string[] Flags);
