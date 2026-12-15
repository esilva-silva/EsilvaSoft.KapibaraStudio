using System.Text;
using System.Text.Json;
using OpenAI.Chat;

namespace EsilvaSoft.KapibaraStudio.Spikes.OpenAiApi;

public sealed record ProposedFunction(string CallId, string Name, string Arguments);
