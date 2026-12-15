using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.SyntaxHighlighting;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;
internal sealed record Vocabulary(string[] Functions, string[] Operators, string[] AggregationStages, string[] AtlasSearchOperators,
    string[] ExtendedJsonTypes, string[] Keywords, string[] DslFunctions, string[] DslRoots);
