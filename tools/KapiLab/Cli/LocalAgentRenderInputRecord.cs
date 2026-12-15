using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.KapiLab.Core;

namespace EsilvaSoft.KapibaraStudio.KapiLab.Cli;

internal sealed record LocalAgentRenderInputRecord(string Schema, string Id, bool Synthetic, LocalAgentPromptInput Input,
    bool AddGenerationPrompt = true, string DisabledReasoningSuffix = Qwen3ChatMlFallbackRenderer.DisabledReasoningSuffix);
