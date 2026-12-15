using EsilvaSoft.KapibaraStudio.Autocomplete.Core.Syntax;

namespace EsilvaSoft.KapibaraStudio.Autocomplete.Core.Context;

internal readonly record struct SiblingCollectionContext(string Collection, string Property, int PipelineOpen);
