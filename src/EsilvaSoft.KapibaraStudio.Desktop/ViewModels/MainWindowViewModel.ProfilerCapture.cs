using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using EsilvaSoft.KapibaraStudio.Core;

namespace EsilvaSoft.KapibaraStudio.Desktop.ViewModels;

public sealed partial class MainWindowViewModel
{
    /// <summary>A pending recovery ticket with its localized label; the raw profile id and state never reach the UI.</summary>
    public sealed record ProfilerCaptureChoice(ProfilerCaptureTicket Ticket, string Display);

    public ObservableCollection<ProfilerCaptureChoice> PendingProfilerCaptures { get; } = [];

    [ObservableProperty]
    private ProfilerCaptureChoice? _selectedProfilerCapture;

    [ObservableProperty]
    private string _profilerConfirmation = string.Empty;

    [ObservableProperty]
    private string _profilerCaptureWarning = string.Empty;

    [ObservableProperty]
    private string _profilerCaptureResults = string.Empty;

    private async Task LoadProfilerCaptureRecoveryAsync()
    {
        try
        {
            var pending = await _workspace.GetPendingProfilerCapturesAsync();
            var selectedId = SelectedProfilerCapture?.Ticket.Id;
            PendingProfilerCaptures.Clear();
            foreach (var ticket in pending)
                PendingProfilerCaptures.Add(DescribeProfilerCapture(ticket));
            SelectedProfilerCapture = PendingProfilerCaptures.FirstOrDefault(item => item.Ticket.Id == selectedId)
                ?? PendingProfilerCaptures.FirstOrDefault();
            ProfilerCaptureWarning = pending.Count == 0 ? string.Empty
                : F("profilerRecoveryPending", pending.Count);
        }
        catch (Exception exception)
        {
            // The template already closes the sentence; a message ending in a period would read "..".
            ProfilerCaptureWarning = F("profilerRecoveryReadFailed", exception.Message.TrimEnd().TrimEnd('.'));
        }
    }

    [RelayCommand]
    private async Task RestoreProfilerCaptureAsync()
    {
        if (SelectedProfile is not { } profile || SelectedProfilerCapture?.Ticket is not { } ticket
            || profile.Id != ticket.ProfileId || ticket.Database != ProfilerConfirmation?.Trim())
        {
            SetError(T("profilerCaptureConfirmRestore"));
            return;
        }
        var confirmation = ProfilerConfirmation.Trim();
        var submitted = false;
        var completed = await RunAsync(async cancellationToken =>
        {
            submitted = true;
            await _workspace.RestoreProfilerCaptureAsync(profile, ticket.Id,
                confirmation, cancellationToken);
        });
        await LoadProfilerCaptureRecoveryAsync();
        if (!completed)
        {
            if (submitted && PendingProfilerCaptures.Any(item => item.Ticket.Id == ticket.Id
                    && item.Ticket.State == ProfilerCaptureState.Uncertain))
            {
                if (ReferenceEquals(SelectedProfile, profile))
                    StatusMessage = T("profilerCaptureEffectUncertain");
                await RecordProfilerAuditAsync(profile, ticket.Database, "profiler.capture.restore.uncertain",
                    T("profilerCaptureEffectUncertain"));
            }
            return;
        }
        ProfilerCaptureResults = string.Empty;
        if (ReferenceEquals(SelectedProfile, profile))
            StatusMessage = F("profilerCaptureRestored", ticket.Database);
        await RecordProfilerAuditAsync(profile, ticket.Database, "profiler.capture.restore",
            F("profilerCaptureRestored", ticket.Database));
    }
    internal ProfilerCaptureChoice DescribeProfilerCapture(ProfilerCaptureTicket ticket)
    {
        var profileName = Profiles.FirstOrDefault(item => item.Id == ticket.ProfileId)?.Name
            ?? (SelectedProfile?.Id == ticket.ProfileId ? SelectedProfile.Name : T("profilerRecoveryUnknownProfile"));
        var state = ticket.State switch
        {
            ProfilerCaptureState.Prepared => T("profilerRecoveryPrepared"),
            ProfilerCaptureState.Active => T("profilerRecoveryActive"),
            _ => T("profilerRecoveryUncertain")
        };
        return new ProfilerCaptureChoice(ticket, F("profilerRecoveryItem", profileName, ticket.Database, state,
            ticket.StartedAtUtc.ToLocalTime().ToString("g", CultureInfo.InvariantCulture)));
    }

    private async Task RecordProfilerAuditAsync(ConnectionProfile profile, string database, string action, string summary)
    {
        try
        {
            await _workspace.SaveAuditAsync(AuditEntry.Create(action, profile.Id, database, null, summary));
        }
        catch (Exception exception)
        {
            if (ReferenceEquals(SelectedProfile, profile)
                && string.Equals(SelectedDatabase, database, StringComparison.Ordinal))
                StatusMessage = summary + " " + F("auditNotRecorded", exception.Message);
        }
    }

}
