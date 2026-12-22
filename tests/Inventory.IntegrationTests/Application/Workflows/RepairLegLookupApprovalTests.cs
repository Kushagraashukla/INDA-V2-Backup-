using Inventory.Application.Modules.Maintenance;
using Inventory.Application.Modules.Transactions;
using Inventory.Domain.Modules.Approvals;
using Inventory.Domain.Modules.Inventory;
using Inventory.Domain.Modules.Maintenance;
using Inventory.Domain.Modules.Transactions;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.IntegrationTests.Application.Workflows;

/// <summary>
/// W4 R-06 (lookup only): a repair leg is valid only when its status is AUTHORISED and it points to an approval request that exists and is
/// APPROVED. Missing, pending, rejected, withdrawn, unknown or unreadable approval data is never valid. The lookup is still called by no
/// posting check, so no exemption exists (TD-08 and TD-16 stay OFF); the other lookup conditions are covered in <c>RepairLegLookupTests</c>.
/// </summary>
public sealed class RepairLegLookupApprovalTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class FakeLegs(Func<IReadOnlyList<RepairLegRow>> rows) : IRepairLegData
    {
        public Task<IReadOnlyList<RepairLegRow>> GetRowsByDispatchDocumentAsync(Guid documentId, CancellationToken cancellationToken) => Task.FromResult(rows());
    }

    private sealed record Scene(WorkflowWorld W, Guid Item, Guid Flow, Guid Document) : IDisposable
    {
        public void Dispose() => W.Dispose();
    }

    private static async Task<Scene> SceneAsync(string serial, bool flowClosed = false)
    {
        var w = await WorkflowWorld.CreateAsync();
        var item = await w.RegisterRifleAsync(serial);
        await w.ReceiveAsync(w.Rifle(item));
        var document = await w.PostAsync(new CreateDocument(DocumentKinds.Transfer, w.Core.Battalion.Id, w.Earlier, [w.Rifle(item)],
            FromStoreId: w.Core.Store.Id, ToStoreId: w.CompanyStore.Id, PresenceCode: HoldingPresences.InTransit));
        await using var context = w.Host.NewContext();
        var flow = new RepairFlow
        {
            SerializedItemId = item, StageCode = "PLACEHOLDER_STAGE", OpenedAt = w.Now, OpenedByUserId = w.AdminUserId,
            ClosedAt = flowClosed ? w.Now : null, CloseOutcomeCode = flowClosed ? "PLACEHOLDER_OUTCOME" : null,
        };
        context.Add(flow);
        await context.SaveChangesAsync(Ct);
        return new Scene(w, item, flow.Id, document);
    }

    /// <summary>Adds a leg for the scene's document; <paramref name="approval"/> null means no request (status-only row), otherwise a request with that status is seeded.</summary>
    private static async Task AddLegAsync(Scene s, string? approval, string status = "AUTHORISED")
    {
        await using var context = s.W.Host.NewContext();
        Guid? requestId = null;
        if (approval is not null)
        {
            var request = new ApprovalRequest
            {
                ActionCode = "TEST.REPAIR_LEG", SubjectType = "test", SubjectId = Guid.NewGuid(), SubjectReference = "test", ScopeUnitId = s.W.Core.Battalion.Id,
                MakerUserId = s.W.AdminUserId, StatusCode = approval, SubmittedAt = s.W.Now, CompletedAt = approval == ApprovalRequestStatuses.Pending ? null : s.W.Now,
            };
            context.Add(request);
            requestId = request.Id;
        }

        context.Add(new RepairDispatch { FlowId = s.Flow, LegCode = "OUTWARD", StatusCode = status, DispatchDocumentId = s.Document, ApprovalRequestId = requestId });
        await context.SaveChangesAsync(Ct);
    }

    private static Task<RepairLegDecision> EvaluateAsync(Scene s, Func<IServiceProvider, RepairLegLookup>? lookup = null) =>
        s.W.Host.RunAsync<IServiceProvider, RepairLegDecision>(async sp =>
        {
            var transactions = sp.GetRequiredService<ITransactionData>();
            var document = (await transactions.FindDocumentAsync(s.Document, Ct))!;
            var lines = await transactions.GetLinesAsync(s.Document, Ct);
            return await (lookup?.Invoke(sp) ?? sp.GetRequiredService<RepairLegLookup>()).EvaluateAsync(document, lines[0], Ct);
        });

    private static RepairLegLookup With(IRepairLegData data, IServiceProvider sp) => new(data, sp.GetRequiredService<IRepairFlowData>(), sp.GetRequiredService<ITransactionData>());

    [Fact]
    public async Task A_row_backed_by_an_approved_request_is_valid()
    {
        using var s = await SceneAsync("RA-1");
        await AddLegAsync(s, ApprovalRequestStatuses.Approved);

        var decision = await EvaluateAsync(s);

        Assert.True(decision.IsExempt);
        Assert.Equal("rpr.leg.exact_match", decision.ReasonCode);
    }

    [Theory]
    [InlineData(ApprovalRequestStatuses.Pending)]
    [InlineData(ApprovalRequestStatuses.Rejected)]
    [InlineData(ApprovalRequestStatuses.Withdrawn)]
    public async Task A_row_whose_request_is_not_approved_is_not_valid(string approvalStatus)
    {
        using var s = await SceneAsync("RA-2");
        await AddLegAsync(s, approvalStatus);

        var decision = await EvaluateAsync(s);

        Assert.False(decision.IsExempt);
        Assert.Equal("rpr.leg.approval_not_approved", decision.ReasonCode);
    }

    [Fact]
    public async Task A_status_only_row_with_no_approval_reference_is_not_valid()
    {
        using var s = await SceneAsync("RA-3");
        await AddLegAsync(s, approval: null);

        var decision = await EvaluateAsync(s);

        Assert.False(decision.IsExempt);
        Assert.Equal("rpr.leg.approval_missing", decision.ReasonCode);
    }

    [Fact]
    public async Task A_dangling_reference_an_unknown_status_and_unreadable_approval_data_all_fail_closed()
    {
        using var s = await SceneAsync("RA-4");
        await AddLegAsync(s, ApprovalRequestStatuses.Approved);
        var row = new RepairLegRow(Guid.NewGuid(), s.Document, "OUTWARD", "AUTHORISED", s.Flow, s.Item, null, Guid.NewGuid(), ApprovalRequestStatuses.Approved);

        Assert.True((await EvaluateAsync(s, sp => With(new FakeLegs(() => [row]), sp))).IsExempt);   // control: the same row with an approved request
        Assert.Equal("rpr.leg.approval_not_found", (await EvaluateAsync(s, sp => With(new FakeLegs(() => [row with { ApprovalStatusCode = null }]), sp))).ReasonCode);
        Assert.Equal("rpr.leg.approval_missing", (await EvaluateAsync(s, sp => With(new FakeLegs(() => [row with { ApprovalRequestId = null, ApprovalStatusCode = null }]), sp))).ReasonCode);
        foreach (var odd in new[] { "approved", "UNKNOWN", string.Empty, " APPROVED" })
        {
            Assert.Equal("rpr.leg.approval_not_approved", (await EvaluateAsync(s, sp => With(new FakeLegs(() => [row with { ApprovalStatusCode = odd }]), sp))).ReasonCode);
        }

        // a failing read is not swallowed into validity: the exception propagates, so the caller refuses
        await Assert.ThrowsAsync<InvalidOperationException>(() => EvaluateAsync(s, sp => With(new FakeLegs(() => throw new InvalidOperationException("simulated read failure")), sp)));
    }

    [Fact]
    public async Task The_existing_conditions_still_come_first_a_cancelled_row_or_closed_flow_is_refused_for_its_own_reason_even_with_an_approved_request()
    {
        using var cancelled = await SceneAsync("RA-5");
        await AddLegAsync(cancelled, ApprovalRequestStatuses.Approved, status: "CANCELLED");
        Assert.Equal("rpr.leg.row_not_authorised", (await EvaluateAsync(cancelled)).ReasonCode);

        using var closed = await SceneAsync("RA-6", flowClosed: true);
        await AddLegAsync(closed, ApprovalRequestStatuses.Approved);
        Assert.Equal("rpr.leg.flow_closed", (await EvaluateAsync(closed)).ReasonCode);
    }

    [Fact]
    public async Task The_lookup_reads_the_request_status_at_evaluation_time_and_writes_nothing()
    {
        using var s = await SceneAsync("RA-7");
        await AddLegAsync(s, ApprovalRequestStatuses.Approved);
        Assert.True((await EvaluateAsync(s)).IsExempt);

        // Approved requests are frozen by the schema; the row is repointed to a pending one by hand to show nothing is cached.
        await using (var context = s.W.Host.NewContext())
        {
            var pending = new ApprovalRequest
            {
                ActionCode = "TEST.REPAIR_LEG", SubjectType = "test", SubjectId = Guid.NewGuid(), SubjectReference = "test", ScopeUnitId = s.W.Core.Battalion.Id,
                MakerUserId = s.W.AdminUserId, StatusCode = ApprovalRequestStatuses.Pending, SubmittedAt = s.W.Now,
            };
            context.Add(pending);
            var leg = context.RepairDispatches.Single(d => d.DispatchDocumentId == s.Document);
            leg.ApprovalRequestId = pending.Id;
            await context.SaveChangesAsync(Ct);
        }

        Assert.Equal("rpr.leg.approval_not_approved", (await EvaluateAsync(s)).ReasonCode);
    }
}
