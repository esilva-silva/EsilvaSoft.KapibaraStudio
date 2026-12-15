using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record GateSet(string Version, string SourceHash, GateDefinition[] Gates);
