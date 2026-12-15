using System.Diagnostics;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>Motivo pelo qual um pedido automático foi descartado; vira métrica, nunca texto do editor.</summary>
public enum InlineCompletionCancelReason : byte
{
    Superseded,
    Typing,
    CaretMoved,
    SelectionChanged,
    DocumentChanged,
    ExplicitRequest,
    Disabled,
    Closed
}
