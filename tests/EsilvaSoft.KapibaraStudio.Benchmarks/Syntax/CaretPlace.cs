using BenchmarkDotNet.Attributes;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Text;

namespace EsilvaSoft.KapibaraStudio.Benchmarks.Syntax;

/// <summary>Onde o caret fica no documento sintético: início, meio e fim (posição de digitação real).</summary>
public enum CaretPlace { Start, Middle, End }
