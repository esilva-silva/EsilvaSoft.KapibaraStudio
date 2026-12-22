using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Tests;

internal sealed record ToolFormatEvalHarness(LocalAgentPromptCaptureTestsRecordingModelService Model, LocalAgentProvider Provider,
    ToolFormatEvalSettings Settings, ToolFormatEvalDiagnostics Diagnostics);
