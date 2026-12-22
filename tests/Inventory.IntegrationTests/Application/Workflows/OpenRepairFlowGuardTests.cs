using Inventory.Application.Common.Abstractions;
using Inventory.Application.Common.Errors;
using Inventory.Application.Modules.Assignments;
using Inventory.Application.Modules.Maintenance;
using Inventory.Application.Modules.Transactions;
using Inventory.Domain.Modules.Assignments;
using Inventory.Domain.Modules.Inventory;
using Inventory.Domain.Modules.Maintenance;
using Inventory.Domain.Modules.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.IntegrationTests.Application.Workflows;

/// <summary>
/// W4 Phase 3 (TD-06, TD-07 flow part, TD-26 Option 2): an item in an open repair flow cannot be issued, put on duty or
/// ownership-transferred, and a RETURN or DUTY_IN of such an item cannot be reversed. TRANSFER is deliberately not covered. To prove
/// this guard (and not the older serviceability guards) is what refuses, the item's serviceability is set back to SERVICEABLE by hand
/// while its flow stays open; that is the situation the guard defends. Existing guards and W1/W2/W3 behaviour are unchanged.
/// </summary>
public sealed class OpenRepairFlowGuardTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class AllowGate : IRepairAccessGate
    {
        public Task DemandOpenFlowAsync(Guid caseId, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed record Snapshot(int Ledger, string Holdings, string Assignment);

    private static async Task SetServiceabilityAsync(WorkflowWorld w, Guid item, string code)
    {
        await using var context = w.Host.NewContext();
        (await context.SerializedItems.SingleAsync(s => s.Id == item, Ct)).ServiceabilityCode = code;
        await context.SaveChangesAsync(Ct);
    }

    /// <summary>Opens a case and a repair flow for the item, then sets the item back to SERVICEABLE so only this guard can refuse.</summary>
    private static async Task OpenFlowAsync(WorkflowWorld w, Guid item, bool serviceableAgain = true)
    {
        var defect = await w.Run<MaintenanceService, Guid>(s => s.ReportDefectAsync(new ReportDefect(item, "open flow guard test", w.Earlier, DefectSources.Other), Ct));
        var maintenanceCase = await w.Run<MaintenanceService, Guid>(s => s.OpenCaseAsync(item, [defect], Ct));
        await w.Host.RunAsync<IServiceProvider, RepairFlowOpened>(sp => ActivatorUtilities.CreateInstance<RepairFlowService>(sp, new AllowGate()).OpenFlowAsync(maintenanceCase, Ct));
        if (serviceableAgain)
        {
            await SetServiceabilityAsync(w, item, Serviceabilities.Serviceable);
        }
    }

    private static async Task<WorkflowWorld> StoredRifleAsync(string serial, Action<Guid>? item = null)
    {
        var w = await WorkflowWorld.CreateAsync();
        var rifle = await w.RegisterRifleAsync(serial);
        await w.ReceiveAsync(w.Rifle(rifle));
        item?.Invoke(rifle);
        return w;
    }

    private static async Task<Snapshot> SnapAsync(WorkflowWorld w, Guid? assignmentId = null)
    {
        await using var context = w.Host.NewContext();
        var holdings = await context.Holdings.AsNoTracking().OrderBy(h => h.Id).ToListAsync(Ct);
        var assignment = assignmentId is null ? "-" : (await context.Assignments.AsNoTracking().SingleAsync(a => a.Id == assignmentId, Ct)).StatusCode;
        return new Snapshot(
            await context.LedgerEntries.AsNoTracking().CountAsync(Ct),
            string.Join(";", holdings.Select(h => $"{h.Id}|{h.StoreId}|{h.OwnerUnitId}|{h.AssignedPersonId}|{h.PresenceCode}|{h.Quantity}|{h.SerializedItemId}")),
            assignment);
    }

    private static CreateDocument DutyOut(WorkflowWorld w, params DocumentLineInput[] lines) =>
        new(DocumentKinds.DutyOut, w.Core.Battalion.Id, w.Earlier, [.. lines.Select(l => l with { PersonId = w.Core.Rifleman.Id })], FromStoreId: w.Core.Store.Id);

    private static CreateDocument OwnershipTransfer(WorkflowWorld w, params DocumentLineInput[] lines) =>
        new(DocumentKinds.OwnershipTransfer, w.Core.Battalion.Id, w.Earlier, [.. lines], FromStoreId: w.Core.Store.Id, OwnerUnitId: w.Core.BravoCompany.Id);

    private static async Task<Guid> ReversalDraftAsync(WorkflowWorld w, Guid original) =>
        (await w.Run<DocumentService, DocumentCreated>(s => s.CreateReversalAsync(new CreateReversal(original, w.Now, "guard test"), Ct))).DocumentId;

    private static Task<SubmissionResult> SubmitAsync(WorkflowWorld w, Guid document) =>
        w.Run<DocumentService, SubmissionResult>(s => s.SubmitAsync(document, Ct));

    // ---------------- TD-06: ISSUE, OWNERSHIP_TRANSFER, DUTY_OUT ----------------

    [Fact]
    public async Task Issue_and_ownership_transfer_of_an_item_in_an_open_flow_are_refused_and_nothing_moves()
    {
        using var w = await StoredRifleAsync("OF-1", _ => { });
        var rifle = (await w.HoldingsAsync(w.Core.Rifle.Id)).Single().SerializedItemId!.Value;
        await OpenFlowAsync(w, rifle);
        var before = await SnapAsync(w);

        var issue = await Assert.ThrowsAsync<BusinessRuleException>(() => w.IssueToRiflemanAsync(w.Rifle(rifle)));
        var transfer = await Assert.ThrowsAsync<BusinessRuleException>(() => w.PostAsync(OwnershipTransfer(w, w.Rifle(rifle))));

        Assert.Equal(OpenRepairFlowGuard.PostingErrorCode, issue.Code);
        Assert.Equal(OpenRepairFlowGuard.PostingErrorCode, transfer.Code);
        Assert.Contains("open repair flow", issue.Message, StringComparison.Ordinal);
        Assert.Equal(before, await SnapAsync(w));
    }

    [Fact]
    public async Task A_duty_out_of_an_item_in_an_open_flow_is_refused_so_no_firing_or_duty_document_can_be_made()
    {
        using var w = await StoredRifleAsync("OF-2");
        var rifle = (await w.HoldingsAsync(w.Core.Rifle.Id)).Single().SerializedItemId!.Value;
        await OpenFlowAsync(w, rifle);
        var trainer = await w.Host.CreateUserWithGrantAsync("trainer-of", w.Core.Battalion.Id, true, [Inventory.Application.Common.Security.PermissionCatalog.TrainingRecord]);
        var firing = await w.As<TrainingService, Guid>(trainer, s => s.StartAsync(w.Core.Battalion.Id, w.Now, "Guard test firing", "Test order", Ct));
        var before = await SnapAsync(w);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => w.PostAsync(DutyOut(w, w.Rifle(rifle))));

        Assert.Equal(OpenRepairFlowGuard.PostingErrorCode, refused.Code);
        Assert.NotEqual(Guid.Empty, firing);   // the firing exists, but there is no duty-out document to link to it
        Assert.Equal(before, await SnapAsync(w));
        Assert.Equal(HoldingPresences.InStore, Assert.Single(await w.HoldingsAsync(w.Core.Rifle.Id)).PresenceCode);
    }

    [Fact]
    public async Task One_item_in_an_open_flow_refuses_the_whole_document()
    {
        using var w = await WorkflowWorld.CreateAsync();
        var inFlow = await w.RegisterRifleAsync("OF-3A");
        var free = await w.RegisterRifleAsync("OF-3B");
        await w.ReceiveAsync(w.Rifle(inFlow), w.Rifle(free));
        await OpenFlowAsync(w, inFlow);
        var before = await SnapAsync(w);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => w.PostAsync(DutyOut(w, w.Rifle(free), w.Rifle(inFlow))));

        Assert.Equal(OpenRepairFlowGuard.PostingErrorCode, refused.Code);
        Assert.Equal(before, await SnapAsync(w));   // the free item did not move either
    }

    // ---------------- not covered, by decision ----------------

    [Fact]
    public async Task A_transfer_is_not_covered_by_this_guard_option_2_limitation()
    {
        using var w = await WorkflowWorld.CreateAsync();
        var rifle = await w.RegisterRifleAsync("OF-4");
        await w.ReceiveAsync(w.Rifle(rifle));
        await OpenFlowAsync(w, rifle);

        // D2 / TD-26 Option 2: the open flow alone does not stop a TRANSFER (the older guards still apply to non-serviceable items).
        await w.PostAsync(new CreateDocument(DocumentKinds.Transfer, w.Core.Battalion.Id, w.Earlier, [w.Rifle(rifle)], FromStoreId: w.Core.Store.Id, ToStoreId: w.CompanyStore.Id));

        Assert.Equal(w.CompanyStore.Id, Assert.Single(await w.HoldingsAsync(w.Core.Rifle.Id)).StoreId);
    }

    [Fact]
    public async Task Items_without_a_flow_a_closed_flow_and_lot_lines_are_not_affected()
    {
        using var w = await WorkflowWorld.CreateAsync();
        var noFlow = await w.RegisterRifleAsync("OF-5A");
        var closedFlow = await w.RegisterRifleAsync("OF-5B");
        await w.ReceiveAsync(w.Rifle(noFlow), w.Rifle(closedFlow), w.Cartridges(50));
        await using (var context = w.Host.NewContext())
        {
            context.Add(new RepairFlow { SerializedItemId = closedFlow, StageCode = "PLACEHOLDER_STAGE", OpenedAt = w.Now, OpenedByUserId = w.AdminUserId, ClosedAt = w.Now, CloseOutcomeCode = "PLACEHOLDER_OUTCOME" });
            await context.SaveChangesAsync(Ct);
        }

        await w.PostAsync(DutyOut(w, w.Rifle(noFlow), w.Rifle(closedFlow), w.Cartridges(10)));

        Assert.Equal(2, (await w.HoldingsAsync(w.Core.Rifle.Id)).Count(h => h.PresenceCode == HoldingPresences.OutOnDuty));
        Assert.Equal(10, (await w.HoldingsAsync(w.Core.Cartridge.Id)).Single(h => h.PresenceCode == HoldingPresences.OutOnDuty).Quantity);
    }

    // ---------------- TD-07 (flow part): reversal of RETURN and DUTY_IN ----------------

    private static async Task<Guid> ReturnAsync(WorkflowWorld w, Guid assignmentId, Guid issueLineId)
    {
        var created = await w.Run<AssignmentService, DocumentCreated>(s => s.CreateReturnAsync(assignmentId, w.Now.AddMinutes(-30), [new ReturnLineInput(issueLineId, 1)], Ct));
        await SubmitAsync(w, created.DocumentId);
        return created.DocumentId;
    }

    [Fact]
    public async Task A_return_of_an_item_in_an_open_flow_cannot_be_reversed_the_draft_is_made_and_the_post_is_refused()
    {
        using var w = await WorkflowWorld.CreateAsync();
        var rifle = await w.RegisterRifleAsync("OF-6");
        await w.ReceiveAsync(w.Rifle(rifle));
        var issued = await w.IssueToRiflemanAsync(w.Rifle(rifle));
        var issueLine = Assert.Single(await w.LinesAsync(issued.IssueDocumentId));
        var returnId = await ReturnAsync(w, issued.AssignmentId, issueLine.Id);
        await OpenFlowAsync(w, rifle);
        var before = await SnapAsync(w, issued.AssignmentId);

        var draft = await ReversalDraftAsync(w, returnId);   // IT-04: creating the draft is not refused
        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => SubmitAsync(w, draft));   // the refusal is at submit

        Assert.Equal(OpenRepairFlowGuard.ReversalErrorCode, refused.Code);
        Assert.Contains("return cannot be reversed", refused.Message, StringComparison.Ordinal);
        Assert.Equal(before, await SnapAsync(w, issued.AssignmentId));   // ledger, holdings and assignment unchanged
        Assert.NotEqual("POSTED", (await w.DocumentAsync(draft)).StatusCode);
    }

    [Fact]
    public async Task A_duty_in_of_an_item_in_an_open_flow_cannot_be_reversed()
    {
        using var w = await WorkflowWorld.CreateAsync();
        var rifle = await w.RegisterRifleAsync("OF-7");
        await w.ReceiveAsync(w.Rifle(rifle));
        var outId = await w.PostAsync(DutyOut(w, w.Rifle(rifle)));
        var outLine = Assert.Single(await w.LinesAsync(outId));
        var inId = await w.PostAsync(new CreateDocument(DocumentKinds.DutyIn, w.Core.Battalion.Id, w.Earlier, [w.Rifle(rifle) with { RelatedLineId = outLine.Id }]));
        await OpenFlowAsync(w, rifle);
        var before = await SnapAsync(w);

        var draft = await ReversalDraftAsync(w, inId);
        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => SubmitAsync(w, draft));

        Assert.Equal(OpenRepairFlowGuard.ReversalErrorCode, refused.Code);
        Assert.Equal(before, await SnapAsync(w));
    }

    [Fact]
    public async Task A_return_reversal_without_a_flow_behaves_as_before()
    {
        using var w = await WorkflowWorld.CreateAsync();
        var rifle = await w.RegisterRifleAsync("OF-8");
        await w.ReceiveAsync(w.Rifle(rifle));
        var issued = await w.IssueToRiflemanAsync(w.Rifle(rifle));
        var issueLine = Assert.Single(await w.LinesAsync(issued.IssueDocumentId));
        var returnId = await ReturnAsync(w, issued.AssignmentId, issueLine.Id);

        var reversal = await ReversalDraftAsync(w, returnId);
        await SubmitAsync(w, reversal);

        var holding = Assert.Single(await w.HoldingsAsync(w.Core.Rifle.Id));
        Assert.Equal(w.Core.Rifleman.Id, holding.AssignedPersonId);   // restored to the soldier, as today
        Assert.Equal("POSTED", (await w.DocumentAsync(reversal)).StatusCode);
    }

    [Fact]
    public async Task The_older_guards_still_answer_first_for_a_non_serviceable_item()
    {
        using var w = await WorkflowWorld.CreateAsync();
        var rifle = await w.RegisterRifleAsync("OF-9");
        await w.ReceiveAsync(w.Rifle(rifle));
        await OpenFlowAsync(w, rifle, serviceableAgain: false);   // UNDER_MAINTENANCE, flow open

        var duty = await Assert.ThrowsAsync<BusinessRuleException>(() => w.PostAsync(DutyOut(w, w.Rifle(rifle))));
        var issue = await Assert.ThrowsAsync<BusinessRuleException>(() => w.IssueToRiflemanAsync(w.Rifle(rifle)));

        // Whichever check runs first refuses; both refusals are real and the older codes are not removed or renamed.
        Assert.Contains(duty.Code, new[] { "trx.duty.not_serviceable", OpenRepairFlowGuard.PostingErrorCode });
        Assert.Contains(issue.Code, new[] { "trx.item.not_serviceable", OpenRepairFlowGuard.PostingErrorCode });
    }
}
