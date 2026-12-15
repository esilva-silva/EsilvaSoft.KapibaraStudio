using System.Security.Cryptography;
using System.Globalization;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record PointerVerification(string? ArtifactSha256, string Status);
