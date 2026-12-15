using System.Diagnostics;
using System.ComponentModel;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Core;

internal sealed record ProcessMatrixCase(string Id, string Executable, IReadOnlyList<string> Arguments,
    string WorkingDirectory, int TimeoutSeconds, IReadOnlySet<string> EnvironmentAllowlist,
    IReadOnlyDictionary<string, string> Environment);
