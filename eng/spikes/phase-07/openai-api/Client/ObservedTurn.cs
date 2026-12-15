using System.Text;
using System.Text.Json;
using OpenAI.Chat;

namespace EsilvaSoft.KapibaraStudio.Spikes.OpenAiApi;

public sealed record ObservedTurn(string Text, IReadOnlyList<ProposedFunction> Functions, ChatFinishReason? FinishReason);
