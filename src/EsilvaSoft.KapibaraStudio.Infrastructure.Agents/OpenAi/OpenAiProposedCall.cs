namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.OpenAi;

internal sealed record OpenAiProposedCall(
    string NativeId, string Name, string Arguments, OpenAiPendingCall? Pending, string? LocalResult)
{
    internal static string Rejection(string code) => "{\"status\":\"Failed\",\"error\":\"" + code + "\"}";
}
