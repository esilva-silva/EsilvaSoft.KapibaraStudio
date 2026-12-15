using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EsilvaSoft.KapibaraStudio.Core;

public sealed record ProfilerConfigurationResult(
    int Level,
    int? SlowMs,
    decimal? SampleRate,
    bool FilterConfigured);
