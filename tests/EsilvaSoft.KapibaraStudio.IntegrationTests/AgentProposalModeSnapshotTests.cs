using System.Collections.Concurrent;
using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Styling;
using Avalonia.Threading;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Application.Agents.Editing;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Desktop;
using EsilvaSoft.KapibaraStudio.Desktop.Agents;
using EsilvaSoft.KapibaraStudio.Desktop.ViewModels;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.IntegrationTests;

[TestFixture, NonParallelizable, Category("Ui"), Category("Integration")]
public sealed class AgentProposalModeSnapshotTests
{
    private static readonly ThemeVariant[] Themes = [ThemeVariant.Light, ThemeVariant.Dark];

    [TestCase(AgentOperationMode.Agent, AgentOperationMode.Automatic, false, false)]
    [TestCase(AgentOperationMode.AskConfirmations, AgentOperationMode.Automatic, false, false)]
    [TestCase(AgentOperationMode.Automatic, AgentOperationMode.Agent, true, false)]
    [TestCase(AgentOperationMode.Automatic, AgentOperationMode.Automatic, true, false)]
    [TestCase(AgentOperationMode.Agent, AgentOperationMode.Automatic, false, true,
        TestName = "LegacyProposalRequiresReviewWhenConversationIsAutomatic")]
    public Task DelayedProposalUsesOriginatingTurnHandlingAndCapturedBuffer(
        AgentOperationMode origin, AgentOperationMode current, bool shouldApply, bool legacy)
        => HeadlessUnitTestSession.GetOrStartForAssembly(typeof(IntegrationUiTestApp).Assembly).Dispatch(async () =>
        {
            LocalizationViewModel.Current.Language = "pt-BR";
            var notifications = new ConcurrentQueue<Action>();
            var store = new AgentEditProposalStore(notifications.Enqueue);
            var host = new AgentProposalModeSnapshotTestBufferHost();
            using var resolver = store.AttachTextResolver((_, tabId) => tabId == AgentProposalModeSnapshotTestBufferHost.OriginTab ? host.Editor.Text : null);
            await using var chat = new AgentChatViewModel(AgentChatServices.Unavailable with { Proposals = store }, host);
            await chat.Initialization;
            chat.SelectedMode = chat.Modes.Single(option => option.Mode == origin);
            var rig = new AgentProposalModeSnapshotTestProposalRig(origin, chat.ActiveConversation.Id, store, host.CaptureWorkspace());
            if (legacy)
            {
                Assert.That(LineDiff.TryCompute(AgentProposalModeSnapshotTestBufferHost.Original, AgentProposalModeSnapshotTestBufferHost.Proposed, out var hunks), Is.True);
                var proposal = new AgentEditProposal(Guid.NewGuid(), chat.ActiveConversation.Id, null, AgentProposalModeSnapshotTestBufferHost.OriginTab,
                    AgentEditProposalStore.Sha256(AgentProposalModeSnapshotTestBufferHost.Original), AgentProposalModeSnapshotTestBufferHost.Original, AgentProposalModeSnapshotTestBufferHost.Proposed,
                    hunks, DateTimeOffset.UtcNow) { TargetName = "Consulta sintética" };
                Assert.That(proposal.Handling, Is.EqualTo(AgentProposalHandling.ReviewRequired));
                Assert.That(store.Submit(proposal).Registered, Is.True);
            }
            else
            {
                var result = await rig.InvokeAsync();
                Assert.That(result.Succeeded, Is.True, result.ErrorCode);
            }
            Assert.That(notifications, Has.Count.EqualTo(1));
            Assert.That(host.Editor.Text, Is.EqualTo(AgentProposalModeSnapshotTestBufferHost.Original), "The sink only registers before UI dispatch.");
            Assert.That(host.OpenCalls, Is.Zero);

            // The originating turn has finished. Mode and Explorer/active tab now belong to the next request.
            chat.SelectedMode = chat.Modes.Single(option => option.Mode == current);
            host.ActiveTab = "different-tab";
            while (notifications.TryDequeue(out var notification)) notification();
            var card = chat.Items.OfType<AgentEditProposalCardItem>().Single();
            Assert.Multiple(() =>
            {
                Assert.That(card.IsAutomatic, Is.EqualTo(shouldApply));
                Assert.That(host.OpenCalls, Is.EqualTo(shouldApply ? 1 : 0));
                Assert.That(host.LastOpenedTab, Is.EqualTo(shouldApply ? AgentProposalModeSnapshotTestBufferHost.OriginTab : null));
                Assert.That(host.LastOpenedPath, Is.Null);
                Assert.That(host.Editor.Text, Is.EqualTo(shouldApply ? AgentProposalModeSnapshotTestBufferHost.Proposed : AgentProposalModeSnapshotTestBufferHost.Original));
                Assert.That(host.Editor.EditGroups, Is.EqualTo(shouldApply ? 1 : 0));
                Assert.That(card.Entry!.HunkStates.Single(), Is.EqualTo(shouldApply
                    ? AgentEditHunkState.Applied : AgentEditHunkState.Pending));
                Assert.That(card.Entry.Proposal.TabId, Is.EqualTo(AgentProposalModeSnapshotTestBufferHost.OriginTab));
                Assert.That(card.Entry.Proposal.TargetPath, Is.Null);
                Assert.That(rig.MetadataCalls, Is.Zero);
            });

            var window = new Window { Width = 420, Height = 620, Content = new AgentChatPanel { DataContext = chat } };
            window.Show();
            try
            {
                foreach (var theme in Themes)
                {
                    Avalonia.Application.Current!.RequestedThemeVariant = theme;
                    window.UpdateLayout();
                    Dispatcher.UIThread.RunJobs();
                    var directory = UiEvidenceDirectory.Current();
                    Directory.CreateDirectory(directory);
                    using var frame = window.CaptureRenderedFrame();
                    Assert.That(frame, Is.Not.Null);
                    frame!.Save(Path.Combine(directory, $"agent-proposal-origin-{origin}-current-{current}-legacy-{legacy}-{theme}.png"),
                        new Avalonia.Media.Imaging.PngBitmapEncoderOptions());
                }
            }
            finally
            {
                window.Close();
                Avalonia.Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
            }
            AgentEditProposalReviewViewModel? review = null;
            chat.ProposalReviewRequested += (_, requested) => review = requested;
            await card.ReviewCommand.ExecuteAsync(null);
            while (notifications.TryDequeue(out var notification)) notification();
            Assert.Multiple(() =>
            {
                Assert.That(review, Is.Not.Null);
                Assert.That(review!.IsAutomatic, Is.EqualTo(shouldApply));
                Assert.That(review.Entry.Proposal.TabId, Is.EqualTo(AgentProposalModeSnapshotTestBufferHost.OriginTab));
                Assert.That(host.OpenCalls, Is.EqualTo(shouldApply ? 2 : 1));
                Assert.That(host.LastOpenedTab, Is.EqualTo(AgentProposalModeSnapshotTestBufferHost.OriginTab));
                Assert.That(host.LastOpenedPath, Is.Null);
                Assert.That(host.Editor.Text, Is.EqualTo(shouldApply ? AgentProposalModeSnapshotTestBufferHost.Proposed : AgentProposalModeSnapshotTestBufferHost.Original));
                Assert.That(host.Editor.EditGroups, Is.EqualTo(shouldApply ? 1 : 0));
            });
            return true;
        }, CancellationToken.None);
}
