using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using EsilvaSoft.KapibaraStudio.Autocomplete.Core;
using EsilvaSoft.KapibaraStudio.LocalAi.Core;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Application;

internal sealed record ModelKey(string Path, AiAccelerationMode Hardware, AiExecutionProvider Provider,
    PrefixCacheMode PrefixCacheMode, int PrefixCacheMaxSessions, DewExecution? DewRoute);
