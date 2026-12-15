using System.ComponentModel;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

internal readonly record struct InstallationKey(string Path, DateTime LastWriteUtc, long Length, ClaudeCodeVersion MinimumVersion);
