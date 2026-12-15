using System.Text;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

/// <summary>
/// Documento ao redor do cursor para <see cref="CompletionOutputProcessor.CloseInnerDelimiters"/>: o texto antes e
/// depois do cursor no instante do pedido. Vive só durante a limpeza; nada aqui é guardado.
/// </summary>
public readonly record struct InnerCloserContext(string Prefix, string Suffix);
