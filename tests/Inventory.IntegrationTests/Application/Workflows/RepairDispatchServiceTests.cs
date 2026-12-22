using Inventory.Application.Common.Abstractions;
using Inventory.Application.Common.Errors;
using Inventory.Application.Modules.Administration;
using Inventory.Application.Modules.Maintenance;
using Inventory.Application.Modules.Transactions;
using Inventory.Domain.Modules.Administration;
using Inventory.Domain.Modules.Approvals;
using Inventory.Domain.Modules.Inventory;
using Inventory.Domain.Modules.Maintenance;
using Inventory.Domain.Modules.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.IntegrationTests.Application.Workflows;

/// <summary>
/// W4 R-04 and R-05: repair dispatch legs backed by an APPROVED approval request, and the links to the posted dispatch document and its
/// receipt. Access refuses everyone by default (PD-01). Approval requests are seeded directly: which rule, role or deciders produce one is
/// PD-08 and is not assumed. Guard exemptions stay OFF: the guards are unchanged and still refuse a not-serviceable item (last test).
/// Rows are written only by the service under test.
/// </summary>
public sealed class RepairDispatchServiceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class AllowGate : IRepairDispatchAccessGate
    {
        public Task DemandManageLegsAsync(Guid flowId, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed record Scene(WorkflowWorld W, Guid Item, Guid Flow, Guid Dispatch) : IDisposable
    {
        public void Dispose() => W.Dispose();
    }

    /// <summary>Item received, dispatched in transit to the company store (posted while serviceable), flow open. No leg yet.</summary>
    private static async Task<Scene> SceneAsync(string serial, bool acceptanceRequired = true)
    {
        var w = await WorkflowWorld.CreateAsync();
        var item = await w.RegisterRifleAsync(serial);
        await w.ReceiveAsync(w.Rifle(item));
        if (!acceptanceRequired)
        {
            await using var settings = w.Host.NewContext();
            settings.Settings.Add(new Setting { SettingKey = SettingKeys.TechnicalAcceptanceRequired, SettingValue = "false", ValueTypeCode = SettingValueTypes.String });
            await settings.SaveChangesAsync(Ct);
        }

        var dispatch = await TransferInTransitAsync(w, item, w.Core.Store.Id, w.CompanyStore.Id);
        await using var context = w.Host.NewContext();
        var flow = new RepairFlow { SerializedItemId = item, StageCode = "PLACEHOLDER_STAGE", OpenedAt = w.Now, OpenedByUserId = w.AdminUserId };
        context.Add(flow);
        await context.SaveChangesAsync(Ct);
        return new Scene(w, item, flow.Id, dispatch);
    }

    private static Task<Guid> TransferInTransitAsync(WorkflowWorld w, Guid item, Guid from, Guid to) =>
        w.PostAsync(new CreateDocument(DocumentKinds.Transfer, w.Core.Battalion.Id, w.Earlier, [w.Rifle(item)], FromStoreId: from, ToStoreId: to, PresenceCode: HoldingPresences.InTransit));

    private static async Task<Guid> ReceiveDispatchAsync(WorkflowWorld w, Guid dispatch)
    {
        var receipt = (await w.Run<DocumentService, DocumentCreated>(s => s.CreateDispatchReceiptAsync(new CreateDispatchReceipt(dispatch, w.Earlier), Ct))).DocumentId;
        await w.Run<DocumentService>(s => s.AcknowledgeAsync(receipt, w.Core.Rifleman.Id, Ct));
        await w.Run<DocumentService, SubmissionResult>(s => s.SubmitAsync(receipt, Ct));
        return receipt;
    }

    private static async Task<Guid> ReverseAsync(WorkflowWorld w, Guid original)
    {
        var draft = (await w.Run<DocumentService, DocumentCreated>(s => s.CreateReversalAsync(new CreateReversal(original, w.Now, "dispatch service test"), Ct))).DocumentId;
        await w.Run<DocumentService, SubmissionResult>(s => s.SubmitAsync(draft, Ct));
        return draft;
    }

    private static async Task<Guid> ApprovalAsync(WorkflowWorld w, string status = ApprovalRequestStatuses.Approved)
    {
        await using var context = w.Host.NewContext();
        var request = new ApprovalRequest
        {
            ActionCode = "TEST.REPAIR_LEG", SubjectType = "test", SubjectId = Guid.NewGuid(), SubjectReference = "test", ScopeUnitId = w.Core.Battalion.Id,
            MakerUserId = w.AdminUserId, StatusCode = status, SubmittedAt = w.Now, CompletedAt = status == ApprovalRequestStatuses.Pending ? null : w.Now,
        };
        context.Add(request);
        await context.SaveChangesAsync(Ct);
        return request.Id;
    }

    private static Task<T> Service<T>(WorkflowWorld w, Func<RepairDispatchService, Task<T>> action) =>
        w.Host.RunAsync<IServiceProvider, T>(sp => action(ActivatorUtilities.CreateInstance<RepairDispatchService>(sp, new AllowGate())));

    private static Task ServiceVoid(WorkflowWorld w, Func<RepairDispatchService, Task> action) =>
        w.Host.RunAsync<IServiceProvider, int>(async sp =>
        {
            await action(ActivatorUtilities.CreateInstance<RepairDispatchService>(sp, new AllowGate()));
            return 0;
        });

    private static Task<RepairLegAuthorised> AuthoriseAsync(Scene s, string leg, Guid approval, string? workshop = null) =>
        Service(s.W, svc => svc.AuthoriseLegAsync(s.Flow, leg, approval, workshop, Ct));

    private static async Task<RepairDispatch> LegAsync(WorkflowWorld w, Guid id)
    {
        await using var context = w.Host.NewContext();
        return await context.RepairDispatches.AsNoTracking().SingleAsync(d => d.Id == id, Ct);
    }

    private static async Task<int> LegCountAsync(WorkflowWorld w)
    {
        await using var context = w.Host.NewContext();
        return await context.RepairDispatches.CountAsync(Ct);
    }

    private static async Task<string> CodeAsync(Func<Task> action) => (await Assert.ThrowsAsync<BusinessRuleException>(action)).Code;

    // ---------------- access ----------------

    [Fact]
    public async Task The_default_gate_refuses_everyone_and_nothing_is_written()
    {
        using var s = await SceneAsync("RD-1");
        var approval = await ApprovalAsync(s.W);

        await Assert.ThrowsAsync<AccessDeniedException>(() => s.W.Run<RepairDispatchService, RepairLegAuthorised>(x => x.AuthoriseLegAsync(s.Flow, "OUTWARD", approval, null, Ct)));

        Assert.Equal(0, await LegCountAsync(s.W));
    }

    // ---------------- authorising a leg ----------------

    [Fact]
    public async Task A_leg_is_created_only_for_an_approved_request_and_carries_no_document_links()
    {
        using var s = await SceneAsync("RD-2");
        var approval = await ApprovalAsync(s.W);

        var created = await AuthoriseAsync(s, "OUTWARD", approval, "  Workshop X  ");

        var row = await LegAsync(s.W, created.DispatchId);
        Assert.Equal((s.Flow, "OUTWARD", 1, "AUTHORISED", approval, "Workshop X"), (row.FlowId, row.LegCode, row.RoundNo, row.StatusCode, row.ApprovalRequestId, row.WorkshopReference));
        Assert.Null(row.DispatchDocumentId);
        Assert.Null(row.ReceiptDocumentId);
    }

    [Theory]
    [InlineData(ApprovalRequestStatuses.Pending)]
    [InlineData(ApprovalRequestStatuses.Rejected)]
    [InlineData(ApprovalRequestStatuses.Withdrawn)]
    public async Task A_request_that_is_not_approved_authorises_nothing(string status)
    {
        using var s = await SceneAsync("RD-3");
        var approval = await ApprovalAsync(s.W, status);

        Assert.Equal("rpr.leg.approval_not_approved", await CodeAsync(() => AuthoriseAsync(s, "OUTWARD", approval)));
        Assert.Equal("rpr.leg.approval_not_approved", await CodeAsync(() => AuthoriseAsync(s, "OUTWARD", Guid.NewGuid())));
        Assert.Equal(0, await LegCountAsync(s.W));
    }

    [Fact]
    public async Task An_approval_request_backs_one_leg_only_and_a_second_unreceived_leg_is_refused()
    {
        using var s = await SceneAsync("RD-4");
        var approval = await ApprovalAsync(s.W);
        await AuthoriseAsync(s, "OUTWARD", approval);

        Assert.Equal("rpr.leg.approval_in_use", await CodeAsync(() => AuthoriseAsync(s, "OUTWARD", approval)));
        Assert.Equal("rpr.leg.live_leg_exists", await CodeAsync(async () => await AuthoriseAsync(s, "OUTWARD", await ApprovalAsync(s.W))));
        Assert.Equal(1, await LegCountAsync(s.W));
    }

    [Fact]
    public async Task An_invalid_leg_code_an_unknown_flow_and_a_closed_flow_are_refused()
    {
        using var s = await SceneAsync("RD-5");
        var approval = await ApprovalAsync(s.W);

        Assert.Equal("rpr.leg.code_invalid", await CodeAsync(() => AuthoriseAsync(s, "SIDEWAYS", approval)));
        await Assert.ThrowsAnyAsync<Exception>(() => Service(s.W, x => x.AuthoriseLegAsync(Guid.NewGuid(), "OUTWARD", approval, null, Ct)));
        await using (var context = s.W.Host.NewContext())
        {
            (await context.RepairFlows.SingleAsync(f => f.Id == s.Flow, Ct)).ClosedAt = s.W.Now;
            (await context.RepairFlows.SingleAsync(f => f.Id == s.Flow, Ct)).CloseOutcomeCode = "PLACEHOLDER_OUTCOME";
            await context.SaveChangesAsync(Ct);
        }

        Assert.Equal("rpr.leg.flow_closed", await CodeAsync(() => AuthoriseAsync(s, "OUTWARD", approval)));
        Assert.Equal(0, await LegCountAsync(s.W));
    }

    [Fact]
    public async Task A_return_leg_needs_a_received_outward_leg_and_a_new_outward_needs_the_return_received()
    {
        using var s = await SceneAsync("RD-6");

        Assert.Equal("rpr.leg.sequence", await CodeAsync(async () => await AuthoriseAsync(s, "RETURN", await ApprovalAsync(s.W))));

        var outward = await AuthoriseAsync(s, "OUTWARD", await ApprovalAsync(s.W));
        await ServiceVoid(s.W, x => x.LinkDispatchDocumentAsync(outward.DispatchId, s.Dispatch, Ct));
        var receipt = await ReceiveDispatchAsync(s.W, s.Dispatch);
        await ServiceVoid(s.W, x => x.LinkReceiptDocumentAsync(outward.DispatchId, receipt, Ct));

        Assert.Equal("rpr.leg.sequence", await CodeAsync(async () => await AuthoriseAsync(s, "OUTWARD", await ApprovalAsync(s.W))));
        var back = await AuthoriseAsync(s, "RETURN", await ApprovalAsync(s.W));
        Assert.Equal((1, "RETURN"), (back.RoundNo, back.LegCode));
    }

    // ---------------- linking documents ----------------

    [Fact]
    public async Task A_posted_transfer_in_transit_and_its_receipt_are_linked_and_the_leg_is_then_no_longer_live()
    {
        using var s = await SceneAsync("RD-7");
        var leg = await AuthoriseAsync(s, "OUTWARD", await ApprovalAsync(s.W));

        await ServiceVoid(s.W, x => x.LinkDispatchDocumentAsync(leg.DispatchId, s.Dispatch, Ct));
        Assert.Equal((s.Dispatch, (Guid?)null), ((await LegAsync(s.W, leg.DispatchId)).DispatchDocumentId, (await LegAsync(s.W, leg.DispatchId)).ReceiptDocumentId));
        Assert.Equal("rpr.leg.dispatch_already_linked", await CodeAsync(() => ServiceVoid(s.W, x => x.LinkDispatchDocumentAsync(leg.DispatchId, s.Dispatch, Ct))));

        var receipt = await ReceiveDispatchAsync(s.W, s.Dispatch);
        await ServiceVoid(s.W, x => x.LinkReceiptDocumentAsync(leg.DispatchId, receipt, Ct));

        var row = await LegAsync(s.W, leg.DispatchId);
        Assert.Equal((s.Dispatch, receipt, "AUTHORISED"), (row.DispatchDocumentId, row.ReceiptDocumentId, row.StatusCode));
        Assert.Equal("rpr.leg.receipt_already_linked", await CodeAsync(() => ServiceVoid(s.W, x => x.LinkReceiptDocumentAsync(leg.DispatchId, receipt, Ct))));
    }

    [Fact]
    public async Task A_leg_without_an_approved_request_cannot_link_any_document_status_alone_is_not_authority()
    {
        using var s = await SceneAsync("RD-8");
        await using (var context = s.W.Host.NewContext())
        {
            context.Add(new RepairDispatch { FlowId = s.Flow, LegCode = "OUTWARD", StatusCode = "AUTHORISED" });   // status only, no approval request
            await context.SaveChangesAsync(Ct);
        }

        Guid legId;
        await using (var context = s.W.Host.NewContext())
        {
            legId = (await context.RepairDispatches.SingleAsync(Ct)).Id;
        }

        Assert.Equal("rpr.leg.approval_not_approved", await CodeAsync(() => ServiceVoid(s.W, x => x.LinkDispatchDocumentAsync(legId, s.Dispatch, Ct))));
        Assert.Null((await LegAsync(s.W, legId)).DispatchDocumentId);
    }

    [Fact]
    public async Task A_document_that_is_not_a_valid_dispatch_of_the_flow_item_is_refused_and_the_link_is_rolled_back()
    {
        using var s = await SceneAsync("RD-9");
        var leg = await AuthoriseAsync(s, "OUTWARD", await ApprovalAsync(s.W));
        var other = await s.W.RegisterRifleAsync("RD-9-OTHER");
        await s.W.ReceiveAsync(s.W.Rifle(other));
        var otherDispatch = await TransferInTransitAsync(s.W, other, s.W.Core.Store.Id, s.W.CompanyStore.Id);
        Assert.Equal("rpr.leg.document_item_mismatch", await CodeAsync(() => ServiceVoid(s.W, x => x.LinkDispatchDocumentAsync(leg.DispatchId, otherDispatch, Ct))));

        await ReverseAsync(s.W, s.Dispatch);   // the item is back in the sending store; the original dispatch is now reversed
        Assert.Equal("rpr.leg.document_not_valid_dispatch", await CodeAsync(() => ServiceVoid(s.W, x => x.LinkDispatchDocumentAsync(leg.DispatchId, s.Dispatch, Ct))));
        var plain = await s.W.PostAsync(new CreateDocument(DocumentKinds.Transfer, s.W.Core.Battalion.Id, s.W.Now, [s.W.Rifle(s.Item)],
            FromStoreId: s.W.Core.Store.Id, ToStoreId: s.W.CompanyStore.Id));   // a TRANSFER that is not in transit
        Assert.Equal("rpr.leg.document_not_valid_dispatch", await CodeAsync(() => ServiceVoid(s.W, x => x.LinkDispatchDocumentAsync(leg.DispatchId, plain, Ct))));
        Assert.Null((await LegAsync(s.W, leg.DispatchId)).DispatchDocumentId);
    }

    [Fact]
    public async Task One_document_cannot_be_linked_to_two_legs()
    {
        using var s = await SceneAsync("RD-10", acceptanceRequired: false);
        var first = await AuthoriseAsync(s, "OUTWARD", await ApprovalAsync(s.W));
        await ServiceVoid(s.W, x => x.LinkDispatchDocumentAsync(first.DispatchId, s.Dispatch, Ct));
        var receipt = await ReceiveDispatchAsync(s.W, s.Dispatch);
        await ServiceVoid(s.W, x => x.LinkReceiptDocumentAsync(first.DispatchId, receipt, Ct));
        var back = await AuthoriseAsync(s, "RETURN", await ApprovalAsync(s.W));

        Assert.Equal("rpr.leg.document_already_linked", await CodeAsync(() => ServiceVoid(s.W, x => x.LinkDispatchDocumentAsync(back.DispatchId, s.Dispatch, Ct))));
        var returnDispatch = await TransferInTransitAsync(s.W, s.Item, s.W.CompanyStore.Id, s.W.Core.Store.Id);
        await ServiceVoid(s.W, x => x.LinkDispatchDocumentAsync(back.DispatchId, returnDispatch, Ct));
        Assert.Equal("rpr.leg.document_already_linked", await CodeAsync(() => ServiceVoid(s.W, x => x.LinkReceiptDocumentAsync(back.DispatchId, receipt, Ct))));
    }

    [Fact]
    public async Task A_receipt_needs_the_dispatch_linked_first_must_belong_to_that_dispatch_and_must_not_be_reversed()
    {
        using var s = await SceneAsync("RD-11");
        var leg = await AuthoriseAsync(s, "OUTWARD", await ApprovalAsync(s.W));
        var receipt = await ReceiveDispatchAsync(s.W, s.Dispatch);

        Assert.Equal("rpr.leg.dispatch_not_linked", await CodeAsync(() => ServiceVoid(s.W, x => x.LinkReceiptDocumentAsync(leg.DispatchId, receipt, Ct))));
        await ServiceVoid(s.W, x => x.LinkDispatchDocumentAsync(leg.DispatchId, s.Dispatch, Ct));
        Assert.Equal("rpr.leg.receipt_mismatch", await CodeAsync(() => ServiceVoid(s.W, x => x.LinkReceiptDocumentAsync(leg.DispatchId, s.Dispatch, Ct))));   // the dispatch itself is not a receipt

        await ReverseAsync(s.W, receipt);
        Assert.Equal("rpr.leg.document_reversed", await CodeAsync(() => ServiceVoid(s.W, x => x.LinkReceiptDocumentAsync(leg.DispatchId, receipt, Ct))));
        Assert.Null((await LegAsync(s.W, leg.DispatchId)).ReceiptDocumentId);
    }

    // ---------------- a full round, D-03 and the exemption switch ----------------

    [Fact]
    public async Task A_full_round_goes_out_and_back_and_a_second_round_can_start_with_the_next_round_number()
    {
        using var s = await SceneAsync("RD-12", acceptanceRequired: false);
        var outward = await AuthoriseAsync(s, "OUTWARD", await ApprovalAsync(s.W));
        await ServiceVoid(s.W, x => x.LinkDispatchDocumentAsync(outward.DispatchId, s.Dispatch, Ct));
        var outwardReceipt = await ReceiveDispatchAsync(s.W, s.Dispatch);
        await ServiceVoid(s.W, x => x.LinkReceiptDocumentAsync(outward.DispatchId, outwardReceipt, Ct));

        var back = await AuthoriseAsync(s, "RETURN", await ApprovalAsync(s.W));
        var returnDispatch = await TransferInTransitAsync(s.W, s.Item, s.W.CompanyStore.Id, s.W.Core.Store.Id);
        await ServiceVoid(s.W, x => x.LinkDispatchDocumentAsync(back.DispatchId, returnDispatch, Ct));
        var returnReceipt = await ReceiveDispatchAsync(s.W, returnDispatch);
        await ServiceVoid(s.W, x => x.LinkReceiptDocumentAsync(back.DispatchId, returnReceipt, Ct));

        var second = await AuthoriseAsync(s, "OUTWARD", await ApprovalAsync(s.W));
        Assert.Equal((1, 1, 2), (outward.RoundNo, back.RoundNo, second.RoundNo));
    }

    [Fact]
    public async Task Reversing_a_linked_receipt_still_clears_its_link_through_the_existing_cleanup_d03_behaviour_is_unchanged()
    {
        using var s = await SceneAsync("RD-13");
        var leg = await AuthoriseAsync(s, "OUTWARD", await ApprovalAsync(s.W));
        await ServiceVoid(s.W, x => x.LinkDispatchDocumentAsync(leg.DispatchId, s.Dispatch, Ct));
        var receipt = await ReceiveDispatchAsync(s.W, s.Dispatch);
        await ServiceVoid(s.W, x => x.LinkReceiptDocumentAsync(leg.DispatchId, receipt, Ct));

        await ReverseAsync(s.W, receipt);

        var row = await LegAsync(s.W, leg.DispatchId);
        Assert.Null(row.ReceiptDocumentId);
        Assert.Equal((s.Dispatch, "AUTHORISED"), (row.DispatchDocumentId, row.StatusCode));
    }

    [Fact]
    public async Task Guard_exemptions_are_off_a_not_serviceable_item_is_still_refused_even_with_an_authorised_leg()
    {
        using var s = await SceneAsync("RD-14");
        await AuthoriseAsync(s, "OUTWARD", await ApprovalAsync(s.W));
        await ReceiveDispatchAsync(s.W, s.Dispatch);
        await using (var context = s.W.Host.NewContext())
        {
            (await context.SerializedItems.SingleAsync(i => i.Id == s.Item, Ct)).ServiceabilityCode = Serviceabilities.UnderMaintenance;
            await context.SaveChangesAsync(Ct);
        }

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => s.W.PostAsync(new CreateDocument(DocumentKinds.Transfer, s.W.Core.Battalion.Id, s.W.Now, [s.W.Rifle(s.Item)],
            FromStoreId: s.W.CompanyStore.Id, ToStoreId: s.W.Core.Store.Id, PresenceCode: HoldingPresences.InTransit)));

        Assert.Contains(refused.Code, new[] { "mnt.acceptance.pending", "trx.item.not_serviceable" });
        await using var check = s.W.Host.NewContext();
        Assert.Equal(HoldingPresences.InStore, (await check.Holdings.AsNoTracking().SingleAsync(h => h.SerializedItemId == s.Item, Ct)).PresenceCode);
    }
}
