using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal enum GpuExecutionMode
{
    Unspecified,
    ViaQueue,
    Standalone,
}
