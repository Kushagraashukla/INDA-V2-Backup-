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
/// W4 dispatch and receipt lifecycle through the real posting pipeline, the TD-25 cleanup handler and the read-only consistency check.
/// The accepted D-03 residual is made visible, never repaired: a leg that shows it is reported and cannot take a new dispatch document.
/// Rows are written only by <see cref="RepairDispatchService"/> except where a test says it hand-makes a state the cleanup can leave.
/// </summary>
public sealed class RepairLegLifecycleTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class AllowGate : IRepairDispatchAccessGate
    {
        public Task DemandManageLegsAsync(Guid flowId, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed record Scene(WorkflowWorld W, Guid Item, Guid Flow, Guid Dispatch, Guid Leg) : IDisposable
    {
        public void Dispose() => W.Dispose();
    }

    private static Task<T> Svc<T>(WorkflowWorld w, Func<RepairDispatchService, Task<T>> action) =>
        w.Host.RunAsync<IServiceProvider, T>(sp => action(ActivatorUtilities.CreateInstance<RepairDispatchService>(sp, new AllowGate())));

    private static Task SvcVoid(WorkflowWorld w, Func<RepairDispatchService, Task> action) =>
        w.Host.RunAsync<IServiceProvider, int>(async sp =>
        {
            await action(ActivatorUtilities.CreateInstance<RepairDispatchService>(sp, new AllowGate()));
            return 0;
        });

    private static Task<Guid> InTransitAsync(WorkflowWorld w, Guid item, Guid from, Guid to, DateTime at) =>
        w.PostAsync(new CreateDocument(DocumentKinds.Transfer, w.Core.Battalion.Id, at, [w.Rifle(item)], FromStoreId: from, ToStoreId: to, PresenceCode: HoldingPresences.InTransit));

    private static async Task<Guid> ApprovalAsync(WorkflowWorld w, string status = ApprovalRequestStatuses.Approved)
    {
        await using var context = w.Host.NewContext();
        var request = new ApprovalRequest
        {
            ActionCode = "TEST.REPAIR_LEG", SubjectType = "test", SubjectId = Guid.NewGuid(), SubjectReference = "test", ScopeUnitId = w.Core.Battalion.Id,
            MakerUserId = w.AdminUserId, StatusCode = status, SubmittedAt = w.Now, CompletedAt = w.Now,
        };
        context.Add(request);
        await context.SaveChangesAsync(Ct);
        return request.Id;
    }

    /// <summary>Item received, dispatched in transit (posted while serviceable), flow open, OUTWARD leg authorised and linked to the dispatch. No receipt yet.</summary>
    private static async Task<Scene> SceneAsync(string serial)
    {
        var w = await WorkflowWorld.CreateAsync();
        var item = await w.RegisterRifleAsync(serial);
        await w.ReceiveAsync(w.Rifle(item));
        var dispatch = await InTransitAsync(w, item, w.Core.Store.Id, w.CompanyStore.Id, w.Earlier);
        await using var context = w.Host.NewContext();
        var flow = new RepairFlow { SerializedItemId = item, StageCode = "PLACEHOLDER_STAGE", OpenedAt = w.Now, OpenedByUserId = w.AdminUserId };
        context.Add(flow);
        await context.SaveChangesAsync(Ct);
        var leg = await Svc(w, s => s.AuthoriseLegAsync(flow.Id, "OUTWARD", ApprovalAsync(w).GetAwaiter().GetResult(), null, Ct));
        await SvcVoid(w, s => s.LinkDispatchDocumentAsync(leg.DispatchId, dispatch, Ct));
        return new Scene(w, item, flow.Id, dispatch, leg.DispatchId);
    }

    private static async Task<Guid> ReceiveAsync(WorkflowWorld w, Guid dispatch)
    {
        var receipt = (await w.Run<DocumentService, DocumentCreated>(s => s.CreateDispatchReceiptAsync(new CreateDispatchReceipt(dispatch, w.Earlier), Ct))).DocumentId;
        await w.Run<DocumentService>(s => s.AcknowledgeAsync(receipt, w.Core.Rifleman.Id, Ct));
        await w.Run<DocumentService, SubmissionResult>(s => s.SubmitAsync(receipt, Ct));
        return receipt;
    }

    private static async Task ReverseAsync(WorkflowWorld w, Guid original)
    {
        var draft = (await w.Run<DocumentService, DocumentCreated>(s => s.CreateReversalAsync(new CreateReversal(original, w.Now, "lifecycle test"), Ct))).DocumentId;
        await w.Run<DocumentService, SubmissionResult>(s => s.SubmitAsync(draft, Ct));
    }

    private static async Task<RepairDispatch> LegAsync(WorkflowWorld w, Guid id)
    {
        await using var context = w.Host.NewContext();
        return await context.RepairDispatches.AsNoTracking().SingleAsync(d => d.Id == id, Ct);
    }

    private static Task<IReadOnlyList<RepairLegFinding>> CheckAsync(WorkflowWorld w, Guid? flow = null) =>
        w.Host.RunAsync<RepairLegConsistencyChecker, IReadOnlyList<RepairLegFinding>>(c => c.CheckAsync(flow, Ct));

    private static async Task<string> CodeAsync(Func<Task> action) => (await Assert.ThrowsAsync<BusinessRuleException>(action)).Code;

    [Fact]
    public async Task A_clean_leg_has_no_findings_and_the_check_changes_nothing()
    {
        using var s = await SceneAsync("RL-1");
        var receipt = await ReceiveAsync(s.W, s.Dispatch);
        await SvcVoid(s.W, x => x.LinkReceiptDocumentAsync(s.Leg, receipt, Ct));
        var before = await LegAsync(s.W, s.Leg);

        Assert.Empty(await CheckAsync(s.W));
        Assert.Empty(await CheckAsync(s.W, s.Flow));

        var after = await LegAsync(s.W, s.Leg);
        Assert.Equal((before.RowVersion, before.DispatchDocumentId, before.ReceiptDocumentId, before.StatusCode), (after.RowVersion, after.DispatchDocumentId, after.ReceiptDocumentId, after.StatusCode));
    }

    [Fact]
    public async Task A_reversed_dispatch_without_a_receipt_is_cleaned_and_the_leg_takes_a_new_valid_dispatch()
    {
        using var s = await SceneAsync("RL-2");

        await ReverseAsync(s.W, s.Dispatch);

        Assert.Null((await LegAsync(s.W, s.Leg)).DispatchDocumentId);   // cleared by the TD-25 cleanup handler
        Assert.Empty(await CheckAsync(s.W));
        var again = await InTransitAsync(s.W, s.Item, s.W.Core.Store.Id, s.W.CompanyStore.Id, s.W.Now);
        await SvcVoid(s.W, x => x.LinkDispatchDocumentAsync(s.Leg, again, Ct));
        Assert.Equal(again, (await LegAsync(s.W, s.Leg)).DispatchDocumentId);
        Assert.Empty(await CheckAsync(s.W));
    }

    [Fact]
    public async Task A_reversed_receipt_is_cleaned_and_the_leg_is_consistent_again_a_second_receipt_is_refused_by_the_existing_pipeline()
    {
        using var s = await SceneAsync("RL-3");
        var first = await ReceiveAsync(s.W, s.Dispatch);
        await SvcVoid(s.W, x => x.LinkReceiptDocumentAsync(s.Leg, first, Ct));

        await ReverseAsync(s.W, first);

        var row = await LegAsync(s.W, s.Leg);
        Assert.Null(row.ReceiptDocumentId);
        Assert.Equal(s.Dispatch, row.DispatchDocumentId);
        Assert.Empty(await CheckAsync(s.W));
        // Existing behaviour, not changed here: a dispatch whose receipt was reversed cannot be received again (correction route: PD-20, pending).
        Assert.Equal("trx.dispatch.received", await CodeAsync(() => s.W.Run<DocumentService, DocumentCreated>(x => x.CreateDispatchReceiptAsync(new CreateDispatchReceipt(s.Dispatch, s.W.Earlier), Ct))));
    }

    [Fact]
    public async Task The_d03_residual_is_reported_and_a_leg_with_a_receipt_but_no_dispatch_link_takes_no_new_dispatch()
    {
        using var s = await SceneAsync("RL-4");
        await using (var settings = s.W.Host.NewContext())
        {
            settings.Settings.Add(new Setting { SettingKey = SettingKeys.TechnicalAcceptanceRequired, SettingValue = "false", ValueTypeCode = SettingValueTypes.String });
            await settings.SaveChangesAsync(Ct);
        }

        var receipt = await ReceiveAsync(s.W, s.Dispatch);
        await SvcVoid(s.W, x => x.LinkReceiptDocumentAsync(s.Leg, receipt, Ct));
        // Hand-made state the accepted D-03 residual can leave: the dispatch link cleared while the receipt link was kept.
        await using (var context = s.W.Host.NewContext())
        {
            (await context.RepairDispatches.SingleAsync(d => d.Id == s.Leg, Ct)).DispatchDocumentId = null;
            await context.SaveChangesAsync(Ct);
        }

        var finding = Assert.Single(await CheckAsync(s.W));
        Assert.Equal((s.Leg, RepairLegConsistencyChecker.ReceiptWithoutDispatch), (finding.DispatchId, finding.Code));
        var other = await InTransitAsync(s.W, s.Item, s.W.CompanyStore.Id, s.W.Core.Store.Id, s.W.Now);
        Assert.Equal("rpr.leg.links_inconsistent", await CodeAsync(() => SvcVoid(s.W, x => x.LinkDispatchDocumentAsync(s.Leg, other, Ct))));
        Assert.Null((await LegAsync(s.W, s.Leg)).DispatchDocumentId);
    }

    [Fact]
    public async Task Hand_made_inconsistencies_are_each_reported_with_their_own_code()
    {
        using var s = await SceneAsync("RL-5");
        var receipt = await ReceiveAsync(s.W, s.Dispatch);
        await SvcVoid(s.W, x => x.LinkReceiptDocumentAsync(s.Leg, receipt, Ct));
        var otherItem = await s.W.RegisterRifleAsync("RL-5-OTHER");
        await s.W.ReceiveAsync(s.W.Rifle(otherItem));
        var otherDispatch = await InTransitAsync(s.W, otherItem, s.W.Core.Store.Id, s.W.CompanyStore.Id, s.W.Earlier);
        var otherReceipt = await ReceiveAsync(s.W, otherDispatch);

        await using (var context = s.W.Host.NewContext())
        {
            var leg = await context.RepairDispatches.SingleAsync(d => d.Id == s.Leg, Ct);
            leg.ReceiptDocumentId = otherReceipt;                          // a receipt of a different dispatch
            leg.ApprovalRequestId = await ApprovalAsync(s.W, ApprovalRequestStatuses.Rejected);   // status AUTHORISED but not backed by an approved request
            await context.SaveChangesAsync(Ct);
        }

        var codes = (await CheckAsync(s.W)).Select(f => f.Code).Order(StringComparer.Ordinal).ToList();
        Assert.Equal([RepairLegConsistencyChecker.AuthorisedWithoutApprovedRequest, RepairLegConsistencyChecker.ReceiptNotOfDispatch], codes);

        // A reversed document that the cleanup did not clear (the kept-link residual) is reported for each link.
        await ReverseAsync(s.W, receipt);
        await using (var context = s.W.Host.NewContext())
        {
            var leg = await context.RepairDispatches.SingleAsync(d => d.Id == s.Leg, Ct);
            leg.ReceiptDocumentId = receipt;
            leg.ApprovalRequestId = await ApprovalAsync(s.W);
            await context.SaveChangesAsync(Ct);
        }

        Assert.Equal([RepairLegConsistencyChecker.ReceiptDocumentReversed], (await CheckAsync(s.W)).Select(f => f.Code).ToList());
    }
}
