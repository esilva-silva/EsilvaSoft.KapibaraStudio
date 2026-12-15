using EsilvaSoft.KapibaraStudio.Application.Agents;
namespace EsilvaSoft.KapibaraStudio.Infrastructure.Agents.ClaudeCode;

internal readonly record struct Evaluation(
    string? Directory, ClaudeCodeWorkspaceRejection Rejection, ClaudeCodeProtectedArea Area = ClaudeCodeProtectedArea.None,
    ClaudeCodeProtectedRelation Relation = ClaudeCodeProtectedRelation.None);
