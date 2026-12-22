using Inventory.Application.Common.Errors;
using Inventory.Application.Modules.Maintenance;
using Inventory.Application.Modules.Transactions;
using Inventory.Domain.Modules.Inventory;
using Inventory.Domain.Modules.Maintenance;
using Inventory.Domain.Modules.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Inventory.IntegrationTests.Application.Workflows;

/// <summary>
/// W4 TD-25 / D-03, limited Prototype B (owner-approved): after a posted reversal, the repair row's link to the reversed receipt or
/// dispatch is cleared; the row status is never changed; if clearing a receipt link would create a second live leg for the flow the cleanup is
/// skipped and the link kept (known residual D-03 limitation); a reversal is never refused or failed by the cleanup. PD-20 is pending.
/// </summary>
public sealed class RepairLegReversalHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class ThrowingData : IRepairLinkCleanupData
    {
        public Task<IReadOnlyList<Guid>> FindRowIdsByReceiptDocumentAsync(Guid documentId, CancellationToken cancellationToken) => throw new InvalidOperationException("boom");

        public Task<IReadOnlyList<Guid>> FindRowIdsByDispatchDocumentAsync(Guid documentId, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Guid>>([Guid.NewGuid()]);

        public Task<bool> TryClearReceiptLinkAsync(Guid rowId, Guid receiptDocumentId, CancellationToken cancellationToken) => throw new InvalidOperationException("boom");

        public Task<bool> TryClearDispatchLinkAsync(Guid rowId, Guid dispatchDocumentId, CancellationToken cancellationToken) => throw new InvalidOperationException("boom");
    }

    private sealed record Scene(WorkflowWorld W, Guid Item, Guid Dispatch, Guid Receipt, Guid Flow, Guid Row1) : IDisposable
    {
        public void Dispose() => W.Dispose();
    }

    /// <summary>Item dispatched and received (serviceable), flow open, OUTWARD row linked to both documents (rows are hand-seeded: no service writes them yet).</summary>
    private static async Task<Scene> SceneAsync(string serial, string row1Status = "AUTHORISED")
    {
        var w = await WorkflowWorld.CreateAsync();
        var item = await w.RegisterRifleAsync(serial);
        await w.ReceiveAsync(w.Rifle(item));
        var dispatch = await w.PostAsync(new CreateDocument(DocumentKinds.Transfer, w.Core.Battalion.Id, w.Earlier, [w.Rifle(item)],
            FromStoreId: w.Core.Store.Id, ToStoreId: w.CompanyStore.Id, PresenceCode: HoldingPresences.InTransit));
        var receipt = (await w.Run<DocumentService, DocumentCreated>(s => s.CreateDispatchReceiptAsync(new CreateDispatchReceipt(dispatch, w.Earlier), Ct))).DocumentId;
        await w.Run<DocumentService>(s => s.AcknowledgeAsync(receipt, w.Core.Rifleman.Id, Ct));
        await w.Run<DocumentService, SubmissionResult>(s => s.SubmitAsync(receipt, Ct));
        await using var context = w.Host.NewContext();
        var flow = new RepairFlow { SerializedItemId = item, StageCode = "PLACEHOLDER_STAGE", OpenedAt = w.Now, OpenedByUserId = w.AdminUserId };
        var row = new RepairDispatch { FlowId = flow.Id, LegCode = "OUTWARD", StatusCode = row1Status, DispatchDocumentId = dispatch, ReceiptDocumentId = receipt };
        context.AddRange(flow, row);
        await context.SaveChangesAsync(Ct);
        return new Scene(w, item, dispatch, receipt, flow.Id, row.Id);
    }

    private static async Task<RepairDispatch> RowAsync(WorkflowWorld w, Guid id)
    {
        await using var context = w.Host.NewContext();
        return await context.RepairDispatches.AsNoTracking().SingleAsync(d => d.Id == id, Ct);
    }

    private static async Task<Guid> AddRow2Async(WorkflowWorld w, Guid flow, string status = "AUTHORISED")
    {
        await using var context = w.Host.NewContext();
        var row = new RepairDispatch { FlowId = flow, LegCode = "RETURN", StatusCode = status };
        context.Add(row);
        await context.SaveChangesAsync(Ct);
        return row.Id;
    }

    private static async Task<Guid> ReverseAsync(WorkflowWorld w, Guid original)
    {
        var draft = (await w.Run<DocumentService, DocumentCreated>(s => s.CreateReversalAsync(new CreateReversal(original, w.Now, "handler test"), Ct))).DocumentId;
        await w.Run<DocumentService, SubmissionResult>(s => s.SubmitAsync(draft, Ct));
        return draft;
    }

    private static async Task<string> HoldingAsync(WorkflowWorld w)
    {
        var h = Assert.Single(await w.HoldingsAsync(w.Core.Rifle.Id));
        return $"{(h.StoreId == w.Core.Store.Id ? "KOTE" : "COY")}/{h.PresenceCode}";
    }

    // ---------------- normal cases ----------------

    [Fact]
    public async Task A_reversed_receipt_clears_the_receipt_link_and_leaves_the_status_and_the_dispatch_link()
    {
        using var s = await SceneAsync("RH-1");
        var before = await RowAsync(s.W, s.Row1);

        var reversal = await ReverseAsync(s.W, s.Receipt);

        Assert.Equal(DocumentStatuses.Posted, (await s.W.DocumentAsync(reversal)).StatusCode);
        var after = await RowAsync(s.W, s.Row1);
        Assert.Null(after.ReceiptDocumentId);
        Assert.Equal(s.Dispatch, after.DispatchDocumentId);
        Assert.Equal("AUTHORISED", after.StatusCode);
        Assert.Equal(before.RowVersion + 1, after.RowVersion);
        Assert.Equal("KOTE/IN_TRANSIT", await HoldingAsync(s.W));   // matches the row again: a dispatched leg awaiting receipt
        await using var context = s.W.Host.NewContext();
        Assert.Equal(1, await context.RepairDispatches.CountAsync(d => d.StatusCode == "AUTHORISED" && d.ReceiptDocumentId == null, Ct));
        Assert.Null((await context.RepairFlows.AsNoTracking().SingleAsync(f => f.Id == s.Flow, Ct)).ClosedAt);   // the flow is untouched
    }

    [Fact]
    public async Task A_reversed_dispatch_clears_the_dispatch_link_after_the_receipt_was_reversed_first()
    {
        using var s = await SceneAsync("RH-2");

        await ReverseAsync(s.W, s.Receipt);
        await ReverseAsync(s.W, s.Dispatch);

        var row = await RowAsync(s.W, s.Row1);
        Assert.Null(row.ReceiptDocumentId);
        Assert.Null(row.DispatchDocumentId);
        Assert.Equal("AUTHORISED", row.StatusCode);
        Assert.Equal("KOTE/IN_STORE", await HoldingAsync(s.W));
    }

    [Fact]
    public async Task A_cancelled_row_is_cleared_even_when_another_leg_is_live_because_it_creates_no_second_live_leg()
    {
        using var s = await SceneAsync("RH-3", row1Status: "CANCELLED");
        var row2 = await AddRow2Async(s.W, s.Flow);

        await ReverseAsync(s.W, s.Receipt);

        var row1 = await RowAsync(s.W, s.Row1);
        Assert.Null(row1.ReceiptDocumentId);
        Assert.Equal("CANCELLED", row1.StatusCode);
        Assert.Equal("AUTHORISED", (await RowAsync(s.W, row2)).StatusCode);
    }

    // ---------------- the conflict rule (residual D-03 limitation) ----------------

    [Fact]
    public async Task When_clearing_would_create_a_second_live_leg_the_cleanup_is_skipped_and_the_reversal_still_posts()
    {
        using var s = await SceneAsync("RH-4");
        var row2 = await AddRow2Async(s.W, s.Flow);   // the RETURN leg is authorised and live
        var row1Before = await RowAsync(s.W, s.Row1);
        var row2Before = await RowAsync(s.W, row2);

        var reversal = await ReverseAsync(s.W, s.Receipt);   // must not throw

        Assert.Equal(DocumentStatuses.Posted, (await s.W.DocumentAsync(reversal)).StatusCode);
        Assert.Equal("KOTE/IN_TRANSIT", await HoldingAsync(s.W));   // the inventory reversal happened
        var row1 = await RowAsync(s.W, s.Row1);
        Assert.Equal(s.Receipt, row1.ReceiptDocumentId);             // link kept: known residual limitation
        Assert.Equal(row1Before.RowVersion, row1.RowVersion);
        Assert.Equal(row1Before.StatusCode, row1.StatusCode);
        var row2After = await RowAsync(s.W, row2);                    // the other leg is not touched
        Assert.Equal(row2Before.StatusCode, row2After.StatusCode);
        Assert.Equal(row2Before.RowVersion, row2After.RowVersion);
        Assert.Null(row2After.ReceiptDocumentId);
    }

    [Fact]
    public async Task A_following_dispatch_reversal_still_clears_its_own_link_even_when_the_receipt_link_was_kept()
    {
        using var s = await SceneAsync("RH-5");
        await AddRow2Async(s.W, s.Flow);
        await ReverseAsync(s.W, s.Receipt);   // receipt link kept (conflict)

        await ReverseAsync(s.W, s.Dispatch);  // the pipeline accepts it: the receipt itself is reversed

        var row = await RowAsync(s.W, s.Row1);
        Assert.Null(row.DispatchDocumentId);
        Assert.Equal(s.Receipt, row.ReceiptDocumentId);   // residual limitation: receipt link kept, dispatch link cleared; status unchanged
        Assert.Equal("AUTHORISED", row.StatusCode);
    }

    // ---------------- reversal behaviour and inventory rules are unchanged ----------------

    [Fact]
    public async Task Reversing_a_dispatch_whose_receipt_is_still_live_is_still_refused_by_the_existing_rule_and_nothing_is_cleared()
    {
        using var s = await SceneAsync("RH-6");
        var before = await RowAsync(s.W, s.Row1);

        var draft = (await s.W.Run<DocumentService, DocumentCreated>(x => x.CreateReversalAsync(new CreateReversal(s.Dispatch, s.W.Now, "handler test"), Ct))).DocumentId;
        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => s.W.Run<DocumentService, SubmissionResult>(x => x.SubmitAsync(draft, Ct)));

        Assert.Equal("trx.reversal.stock_moved", refused.Code);   // the pre-existing pipeline rule; not added by this handler
        var after = await RowAsync(s.W, s.Row1);
        Assert.Equal(before.DispatchDocumentId, after.DispatchDocumentId);
        Assert.Equal(before.ReceiptDocumentId, after.ReceiptDocumentId);
        Assert.Equal(before.RowVersion, after.RowVersion);
    }

    [Fact]
    public async Task Reversals_of_documents_linked_to_no_repair_row_and_non_reversal_postings_change_no_row()
    {
        using var s = await SceneAsync("RH-7");
        var other = await s.W.RegisterRifleAsync("RH-7B");
        await s.W.ReceiveAsync(s.W.Rifle(other));
        var unrelatedTransfer = await s.W.PostAsync(new CreateDocument(DocumentKinds.Transfer, s.W.Core.Battalion.Id, s.W.Earlier, [s.W.Rifle(other)],
            FromStoreId: s.W.Core.Store.Id, ToStoreId: s.W.CompanyStore.Id));
        var before = await RowAsync(s.W, s.Row1);   // the receive, the transfer and the posting above ran with the handler registered

        await ReverseAsync(s.W, unrelatedTransfer);

        var after = await RowAsync(s.W, s.Row1);
        Assert.Equal(before.DispatchDocumentId, after.DispatchDocumentId);
        Assert.Equal(before.ReceiptDocumentId, after.ReceiptDocumentId);
        Assert.Equal(before.RowVersion, after.RowVersion);
    }

    [Fact]
    public async Task The_handler_swallows_an_unexpected_data_failure_so_it_can_never_fail_a_reversal_but_lets_cancellation_through()
    {
        var handler = new RepairLegReversalHandler(new ThrowingData());
        var reversal = new TransactionDocument { DocumentKindCode = DocumentKinds.Reversal, DocumentNumber = "X", ReversesDocumentId = Guid.NewGuid() };

        await handler.OnPostedAsync(reversal, [], Ct);   // completes without throwing

        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var cancelling = new RepairLegReversalHandler(new CancellingData());
        await Assert.ThrowsAsync<OperationCanceledException>(() => cancelling.OnPostedAsync(reversal, [], cancelled.Token));
    }

    private sealed class CancellingData : IRepairLinkCleanupData
    {
        public Task<IReadOnlyList<Guid>> FindRowIdsByReceiptDocumentAsync(Guid documentId, CancellationToken cancellationToken) => throw new OperationCanceledException(cancellationToken);

        public Task<IReadOnlyList<Guid>> FindRowIdsByDispatchDocumentAsync(Guid documentId, CancellationToken cancellationToken) => throw new OperationCanceledException(cancellationToken);

        public Task<bool> TryClearReceiptLinkAsync(Guid rowId, Guid receiptDocumentId, CancellationToken cancellationToken) => Task.FromResult(false);

        public Task<bool> TryClearDispatchLinkAsync(Guid rowId, Guid dispatchDocumentId, CancellationToken cancellationToken) => Task.FromResult(false);
    }

    [Fact]
    public async Task The_verified_lookup_is_consistent_after_a_dispatch_link_is_cleared_no_row_means_not_exempt()
    {
        using var s = await SceneAsync("RH-8");
        await ReverseAsync(s.W, s.Receipt);
        await ReverseAsync(s.W, s.Dispatch);

        var decision = await s.W.Host.RunAsync<IServiceProvider, RepairLegDecision>(async sp =>
        {
            var transactions = (ITransactionData)sp.GetService(typeof(ITransactionData))!;
            var document = (await transactions.FindDocumentAsync(s.Dispatch, Ct))!;
            var line = (await transactions.GetLinesAsync(s.Dispatch, Ct))[0];
            return await ((RepairLegLookup)sp.GetService(typeof(RepairLegLookup))!).EvaluateAsync(document, line, Ct);
        });

        Assert.False(decision.IsExempt);
    }
}
