using System.Text.Json;
using EsilvaSoft.KapibaraStudio.Application;
using EsilvaSoft.KapibaraStudio.Application.Agents;
using EsilvaSoft.KapibaraStudio.Core;
using EsilvaSoft.KapibaraStudio.Core.Agents;
using EsilvaSoft.KapibaraStudio.Testing;

namespace EsilvaSoft.KapibaraStudio.UnitTests;

[TestFixture, Category("Unit")]
public sealed class CopilotConfirmationAuditBoundaryTests
{
    [TestCase(false)]
    [TestCase(true)]
    public async Task FailedConfirmationBridgeReportsUnavailableAndOnlyExplicitRetryCanDispatch(bool bridgeCancellation)
    {
        var rig = new CopilotConfirmationAuditBoundaryTestRig(TimeSpan.FromSeconds(5));
        using var caller = new CancellationTokenSource();
        try
        {
            rig.Prompt.Failure = bridgeCancellation
                ? new OperationCanceledException("private-bridge-canary")
                : new IOException("private-bridge-canary");
            var failed = await rig.InvokeAsync(caller.Token).WaitAsync(TimeSpan.FromSeconds(2));
            Assert.Multiple(() =>
            {
                Assert.That(failed.ErrorCode, Is.EqualTo("ConfirmationUnavailable"));
                Assert.That(failed.StructuredContentJson, Is.Null);
                Assert.That(failed.AuditReason, Is.EqualTo(AgentAuditDecisionReason.PolicyUnavailable));
                Assert.That(rig.Source.Calls, Is.Zero, "A failed bridge cannot authorize access or silently replay the call.");
                Assert.That(rig.Prompt.Calls, Is.EqualTo(1));
                Assert.That(caller.IsCancellationRequested, Is.False);
                Assert.That(rig.Audit.Events, Has.Count.EqualTo(2));
                Assert.That(rig.Audit.Events[1].DecisionReason, Is.EqualTo(AgentAuditDecisionReason.PolicyUnavailable));
                Assert.That(rig.Audit.Events[1].ApprovalState, Is.EqualTo(AgentAuditApprovalState.Pending),
                    "No human decision was received; the audit must not invent rejection or expiry.");
                Assert.That(rig.Audit.Events[1].Outcome, Is.EqualTo(AgentAuditOutcome.Denied));
                Assert.That(rig.Audit.Events[1].OutputBytes, Is.Zero);
                Assert.That(JsonSerializer.Serialize(rig.Audit.Events), Does.Not.Contain("private-bridge-canary"));
            });

            rig.Prompt.Failure = null;
            rig.Audit.Release.TrySetResult();
            var recovered = await rig.InvokeAsync(caller.Token).WaitAsync(TimeSpan.FromSeconds(2));
            Assert.Multiple(() =>
            {
                Assert.That(recovered.Succeeded, Is.True, recovered.ErrorCode);
                Assert.That(rig.Prompt.Calls, Is.EqualTo(2), "The explicit retry requires a fresh human confirmation.");
                Assert.That(rig.Source.Calls, Is.EqualTo(1));
                Assert.That(rig.Audit.Events[3].ApprovalState, Is.EqualTo(AgentAuditApprovalState.ApprovedOnce));
                Assert.That(rig.Audit.Events[1].ApprovalId, Is.Not.EqualTo(rig.Audit.Events[3].ApprovalId));
            });
        }
        finally { rig.Prompt.Dispose(); }
    }

    [TestCase(true, false)]
    [TestCase(false, false)]
    [TestCase(false, true)]
    public async Task ConfirmationCannotDispatchAfterItsWindowExpiresWhileTerminalAuditAwaits(
        bool expire, bool failAudit)
    {
        var rig = new CopilotConfirmationAuditBoundaryTestRig(expire ? TimeSpan.FromMilliseconds(250) : TimeSpan.FromSeconds(5));
        using var caller = new CancellationTokenSource();
        var pending = rig.InvokeAsync(caller.Token);
        try
        {
            await rig.Audit.TerminalEntered.Task.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.That(rig.Source.Calls, Is.Zero, "Durable approval must precede the source.");
            if (expire)
                await rig.Prompt.Expired.Task.WaitAsync(TimeSpan.FromSeconds(2));
            // Current grants remain valid. They cannot renew the human confirmation window.
            rig.RefreshGrants();
            if (failAudit)
                rig.Audit.Release.TrySetException(new IOException("audit-boundary-canary"));
            else
                rig.Audit.Release.TrySetResult();
            var result = await pending.WaitAsync(TimeSpan.FromSeconds(2));

            Assert.Multiple(() =>
            {
                Assert.That(result.Succeeded, Is.EqualTo(!expire && !failAudit));
                Assert.That(result.ErrorCode, Is.EqualTo(expire ? "ConfirmationExpired" : failAudit ? "ConfirmationUnavailable" : null));
                Assert.That(rig.Source.Calls, Is.EqualTo(!expire && !failAudit ? 1 : 0));
                Assert.That(rig.Prompt.Calls, Is.EqualTo(1));
                Assert.That(caller.IsCancellationRequested, Is.False);
                Assert.That(JsonSerializer.Serialize(rig.Audit.Events), Does.Not.Contain("canary"));
            });
            if (expire || failAudit)
            {
                Assert.Multiple(() =>
                {
                    Assert.That(result.StructuredContentJson, Is.Null);
                    Assert.That(result.AuditReason, Is.EqualTo(expire
                        ? AgentAuditDecisionReason.ApprovalExpired : AgentAuditDecisionReason.PolicyUnavailable));
                    Assert.That(rig.Audit.Events.Count, Is.EqualTo(failAudit ? 1 : 2),
                        "No execution intent is written for a confirmation that cannot release the call.");
                });
            }
            if (!failAudit)
            {
                Assert.Multiple(() =>
                {
                    Assert.That(rig.Audit.Events[1].ApprovalState, Is.EqualTo(AgentAuditApprovalState.ApprovedOnce));
                    Assert.That(rig.Audit.Events[1].DecisionReason, Is.EqualTo(AgentAuditDecisionReason.ApprovalGranted));
                    Assert.That(rig.Audit.Events[1].OutputBytes, Is.Zero,
                        "The ledger records the human decision, not execution or result data.");
                });
            }
        }
        finally
        {
            rig.Audit.Release.TrySetResult();
            await pending.WaitAsync(TimeSpan.FromSeconds(2));
            rig.Prompt.Dispose();
        }
    }
}
