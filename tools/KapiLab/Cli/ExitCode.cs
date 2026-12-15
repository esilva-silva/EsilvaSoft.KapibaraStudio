using System.CommandLine;
using System.Globalization;
using System.Text.Json;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Cli;


internal enum ExitCode
{
    Success = 0,
    Failure = 1,
    Usage = 2,
    InvalidInput = 3,
    PackageInvalid = 4,
    ProviderUnavailable = 5,
    GateFailed = 6,
    Drift = 7,
    PrivacyViolation = 8,
    GpuBusy = 9,
    NativeCrash = 10,
    ParityMismatch = 11,
    Cancelled = 12,
}
