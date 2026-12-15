using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.UnitTests.Ai;

// --- Golden file format ---------------------------------------------------------------------------------------
internal sealed record ArtifactGolden(string Text, string Eol, string ShaLf, string ShaCrLf);
