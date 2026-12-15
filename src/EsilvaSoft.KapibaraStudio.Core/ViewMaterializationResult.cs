using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Core;

public sealed record ViewMaterializationResult(
    bool ReplacedExisting,
    string DestinationDefinitionJson);
