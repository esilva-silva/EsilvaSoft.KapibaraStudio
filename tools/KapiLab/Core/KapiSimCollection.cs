using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record KapiSimCollection(string Name, JsonElement[] Documents, KapiSimIndex[] Indexes);
