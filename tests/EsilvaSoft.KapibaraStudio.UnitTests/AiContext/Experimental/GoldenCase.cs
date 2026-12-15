using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using EsilvaSoft.KapibaraStudio.Application.AiContext.Experimental;

namespace EsilvaSoft.KapibaraStudio.UnitTests.AiContext.Experimental;

// --- Golden file ------------------------------------------------------------------------------------------
internal sealed record GoldenCase(string Context, string Sha, string Prefix, string Suffix, string Dictionary);
