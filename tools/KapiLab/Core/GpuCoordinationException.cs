using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;


internal sealed class GpuCoordinationException(string message, Exception? innerException = null)
    : IOException(message, innerException);
