using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

/// <summary>
/// Card of an edit proposal (<c>propose_file_edit</c>): file, <c>+N −M</c>, state in text and the actions
/// "Revisar" (opens/activates the target tab; the hunk review in the editor is CLP-6), "Aplicar tudo" and "Descartar";
/// in the automatic mode "Manter"/"Reverter". The proposal itself lives in <see cref="AgentEditProposalStore"/>; the
/// conversation persists only its ID and a short summary. After a restart the store no longer has it: the card is
/// then read-only ("indisponível após reiniciar").
/// </summary>
public sealed partial class AgentEditProposalCardItem : AgentChatItemViewModel
{
    public AgentEditProposalCardItem(Guid proposalId, string fileName, int added, int removed, AgentEditProposalEntry? entry)
    {
        ProposalId = proposalId;
        FileName = fileName;
        AddedLines = added;
        RemovedLines = removed;
        _entry = entry;
    }

    internal static AgentEditProposalCardItem From(AgentEditProposalEntry entry) =>
        new(entry.Id, entry.Proposal.TargetName ?? (entry.Proposal.TargetPath is { } path ? Path.GetFileName(path) : "Aba sem título"), entry.Proposal.AddedLineCount,
            entry.Proposal.RemovedLineCount, entry)
        {
            TargetPath = entry.Proposal.TargetPath,
            TabId = entry.Proposal.TabId,
        };

    public Guid ProposalId { get; }

    public string FileName { get; }

    public string? TargetPath { get; private init; }

    public string? TabId { get; private init; }

    public int AddedLines { get; }

    public int RemovedLines { get; }

    public string Title => Text.Format("agentProposalTitle", FileName);

    public string CountsText => PersistedCounts ?? Text.Format("agentProposalCounts", AddedLines, RemovedLines);

    public string AddedCountText => Text.Format("agentProposalAddedCount", AddedLines);

    public string RemovedCountText => Text.Format("agentProposalRemovedCount", RemovedLines);

    /// <summary>Counts restored from the persisted summary when the proposal is no longer in memory.</summary>
    public string? PersistedCounts { get; init; }

    public bool HasPersistedCounts => PersistedCounts is not null;

    /// <summary>Accessible summary of the counts ("3 linhas adicionadas, 1 removida").</summary>
    public string CountsAccessibleText => Text.Format("agentProposalCountsAccessible", AddedLines, RemovedLines);

    /// <summary>Persisted summary (no text of the proposal).</summary>
    public string PersistedSummary => FileName + SummarySeparator + CountsText;

    internal const string SummarySeparator = " · ";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText), nameof(IsAvailable), nameof(CanApply), nameof(CanDiscard),
        nameof(ShowKeepRevert), nameof(ShowApplyDiscard))]
    [NotifyCanExecuteChangedFor(nameof(ReviewCommand), nameof(ApplyAllCommand), nameof(DiscardCommand), nameof(KeepCommand), nameof(RevertCommand))]
    private AgentEditProposalEntry? _entry;

    /// <summary>Applied automatically on arrival (Automático): the card offers Manter/Reverter.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowKeepRevert), nameof(ShowApplyDiscard))]
    [NotifyCanExecuteChangedFor(nameof(KeepCommand), nameof(RevertCommand))]
    private bool _isAutomatic;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanApply), nameof(CanDiscard))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorText;

    public bool HasError => !string.IsNullOrEmpty(ErrorText);

    public bool IsAvailable => Entry is not null;

    public bool CanApply => !IsBusy && Entry is { HasPending: true };

    public bool CanDiscard => !IsBusy && Entry is { } entry && (entry.HasPending || entry.HasApplied);

    /// <summary>Automatic proposals with applied hunks offer Manter/Reverter instead of Aplicar/Descartar.</summary>
    public bool ShowKeepRevert => IsAutomatic && Entry is { HasApplied: true } entry &&
        entry.HunkStates.Any(static state => state == AgentEditHunkState.Applied);

    public bool ShowApplyDiscard => IsAvailable && !ShowKeepRevert;

    public string StatusText => Entry is not { } entry
        ? Text.Resolve("agentProposalUnavailable")
        : Text.Resolve(entry.Status switch
        {
            AgentEditProposalStatus.Registered => "agentProposalRegistered",
            AgentEditProposalStatus.Applied => "agentProposalApplied",
            AgentEditProposalStatus.PartiallyApplied => "agentProposalPartial",
            AgentEditProposalStatus.Discarded => "agentProposalDiscarded",
            _ => "agentProposalStale",
        });

    /// <summary>Raised by <see cref="ReviewCommand"/>; the chat activates the tab and forwards it to the store.</summary>
    internal Func<AgentEditProposalCardItem, Task>? ReviewHandler { get; set; }

    internal Func<AgentEditProposalCardItem, Task>? ApplyAllHandler { get; set; }

    internal Func<AgentEditProposalCardItem, Task>? DiscardHandler { get; set; }

    internal Func<AgentEditProposalCardItem, Task>? KeepHandler { get; set; }

    internal Func<AgentEditProposalCardItem, Task>? RevertHandler { get; set; }

    [RelayCommand(CanExecute = nameof(IsAvailable))]
    private Task ReviewAsync() => ReviewHandler?.Invoke(this) ?? Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(CanApply))]
    private Task ApplyAllAsync() => ApplyAllHandler?.Invoke(this) ?? Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(CanDiscard))]
    private Task DiscardAsync() => DiscardHandler?.Invoke(this) ?? Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(ShowKeepRevert))]
    private Task KeepAsync() => KeepHandler?.Invoke(this) ?? Task.CompletedTask;

    [RelayCommand(CanExecute = nameof(ShowKeepRevert))]
    private Task RevertAsync() => RevertHandler?.Invoke(this) ?? Task.CompletedTask;
}
