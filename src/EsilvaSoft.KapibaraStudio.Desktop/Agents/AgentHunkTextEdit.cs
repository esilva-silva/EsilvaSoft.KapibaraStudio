using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Editing;
using EsilvaSoft.KapibaraStudio.Core.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.Agents;


/// <summary>One sequential batch edit associated with the proposal hunk whose anchor it creates or removes.</summary>
public sealed record AgentHunkTextEdit(Guid ProposalId, int HunkIndex, LineDiffTextEdit Edit);
