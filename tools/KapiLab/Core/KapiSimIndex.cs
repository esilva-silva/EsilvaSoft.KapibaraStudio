using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record KapiSimIndex(string Name, JsonElement Keys, bool Unique = false);
