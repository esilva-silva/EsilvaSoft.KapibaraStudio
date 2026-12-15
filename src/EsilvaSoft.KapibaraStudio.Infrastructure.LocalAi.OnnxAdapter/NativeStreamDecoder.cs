using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Application;
using Microsoft.ML.OnnxRuntimeGenAI;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.LocalAi;

/// <summary>
/// Decodificação incremental do próprio GenAI: <c>TokenizerStream.Decode(id)</c> devolve só o texto novo e devolve
/// vazio enquanto a sequência UTF-8 não fecha, sem nunca reprocessar os tokens anteriores.
/// </summary>
internal sealed class NativeStreamDecoder(TokenizerStream stream) : IIncrementalDecoder
{
    public string Append(int token) => stream.Decode(token);
    /// <summary>O stream nativo não expõe descarga: bytes incompletos no fim ficam retidos, como na referência.</summary>
    public string Flush() => "";
    public void Dispose() => stream.Dispose();
}
