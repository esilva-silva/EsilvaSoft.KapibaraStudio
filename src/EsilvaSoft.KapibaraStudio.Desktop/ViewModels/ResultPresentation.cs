using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

internal sealed record ResultPresentation(Dictionary<StructuredResultSet, IReadOnlyList<ResultDocumentViewModel>> Views,
        IReadOnlyList<ResultTextSegment> Segments, string Text, int Unknown, UuidRepresentation Primary);
