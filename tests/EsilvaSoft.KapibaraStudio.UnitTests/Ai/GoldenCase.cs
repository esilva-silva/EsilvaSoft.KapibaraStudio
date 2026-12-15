using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Ai;
internal sealed record GoldenCase(string Prefix, string Suffix, string Dictionary, IReadOnlyDictionary<string, ArtifactGolden> Artifacts);
