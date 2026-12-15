using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record KapiSimDomain(string Schema, string Database, KapiSimCollection[] Collections);
