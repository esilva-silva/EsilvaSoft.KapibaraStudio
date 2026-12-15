using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed class AgentEditProposalHunkViewModel(int index, AgentEditHunk hunk, AgentEditHunkState state)
{
    private static LocalizationViewModel Text => LocalizationViewModel.Current;

    public int Index { get; } = index;
    public string OriginalText { get; } = string.Join("\n", hunk.OriginalLines);
    public string ProposedText { get; } = string.Join("\n", hunk.ProposedLines);
    public AgentEditHunkState State { get; } = state;
    public string StateText => Text.Resolve("agentDiffHunkState." + State);
    public bool CanApply => State == AgentEditHunkState.Pending;
    public bool CanRevert => State is AgentEditHunkState.Applied or AgentEditHunkState.Kept;
}
