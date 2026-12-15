using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.AiContext;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Cli;
internal sealed record ParsedInputRecord(string Id, string Type, AutocompleteRequest Request,
    int PrefixCharacters, int SuffixCharacters)
{
    /// <summary>Prefixo e sufixo completos do registro (antes da janela do contrato), para o fechamento interno do v2.</summary>
    public string Prefix { get; init; } = "";
    public string Suffix { get; init; } = "";
}
