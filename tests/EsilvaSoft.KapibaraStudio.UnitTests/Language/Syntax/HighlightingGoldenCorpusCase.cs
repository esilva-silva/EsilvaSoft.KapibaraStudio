using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core.SyntaxHighlighting;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Language.Syntax;
internal sealed record HighlightingGoldenCorpusCase(string Id, IReadOnlyList<HighlightingGoldenCorpusStep> Steps);
