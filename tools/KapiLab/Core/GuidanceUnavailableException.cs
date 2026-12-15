using System.Text.Json.Serialization;
using Microsoft.ML.OnnxRuntimeGenAI;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed class GuidanceUnavailableException(string exceptionType)
    : Exception($"Guidance indisponível ({exceptionType}).");
