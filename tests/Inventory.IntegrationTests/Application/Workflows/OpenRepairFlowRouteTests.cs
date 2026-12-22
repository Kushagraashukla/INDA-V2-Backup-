using Inventory.Application.Common.Errors;
using Inventory.Application.Common.Security;
using Inventory.Application.Modules.Demands;
using Inventory.Application.Modules.Maintenance;
using Inventory.Application.Modules.Transactions;
using Inventory.Domain.Modules.Demands;
using Inventory.Domain.Modules.Inventory;
using Inventory.Domain.Modules.Maintenance;
using Inventory.Domain.Modules.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.IntegrationTests.Application.Workflows;

/// <summary>
/// W4 Phase 3 verification gap check (new file; no W1/W2 fixture or test is touched): proves the open-repair-flow guard is reached through
/// the DutyService route (PrepareIssueAsync builds a DUTY_OUT draft and validates it) and the Training route (a firing can only be linked
/// to a POSTED DUTY_OUT, which the guard prevents for an item in an open flow). Items are set back to SERVICEABLE so only this guard can refuse.
/// </summary>
public sealed class OpenRepairFlowRouteTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class AllowGate : IRepairAccessGate
    {
        public Task DemandOpenFlowAsync(Guid caseId, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private static async Task OpenFlowAsync(WorkflowWorld w, Guid item)
    {
        var defect = await w.Run<MaintenanceService, Guid>(s => s.ReportDefectAsync(new ReportDefect(item, "route test", w.Earlier, DefectSources.Other), Ct));
        var maintenanceCase = await w.Run<MaintenanceService, Guid>(s => s.OpenCaseAsync(item, [defect], Ct));
        await w.Host.RunAsync<IServiceProvider, RepairFlowOpened>(sp => ActivatorUtilities.CreateInstance<RepairFlowService>(sp, new AllowGate()).OpenFlowAsync(maintenanceCase, Ct));
        await using var context = w.Host.NewContext();
        (await context.SerializedItems.SingleAsync(s => s.Id == item, Ct)).ServiceabilityCode = Serviceabilities.Serviceable;
        await context.SaveChangesAsync(Ct);
    }

    private static async Task<(int Ledger, string Holdings, int Documents)> SnapAsync(WorkflowWorld w)
    {
        await using var context = w.Host.NewContext();
        var holdings = await context.Holdings.AsNoTracking().OrderBy(h => h.Id).ToListAsync(Ct);
        return (await context.LedgerEntries.AsNoTracking().CountAsync(Ct),
            string.Join(";", holdings.Select(h => $"{h.Id}|{h.StoreId}|{h.AssignedPersonId}|{h.PresenceCode}|{h.Quantity}|{h.SerializedItemId}")),
            await context.Documents.AsNoTracking().CountAsync(Ct));
    }

    private static async Task<(Guid UserId, Guid IndentId, Guid LineId)> ApprovedIndentAsync(WorkflowWorld w)
    {
        var user = await w.Host.CreateUserWithGrantAsync("duty-nco", w.Core.Battalion.Id, true, [PermissionCatalog.StockView, PermissionCatalog.DutyIssue]);
        await using var context = w.Host.NewContext();
        var indent = new DutyIndent
        {
            IndentNumber = "IND-TEST-0001", UnitId = w.Core.Battalion.Id, DutyReference = "Route test roster", ExpectedIssueAt = w.Now, ExpectedReturnAt = w.Now.AddHours(8),
            StatusCode = DutyIndentStatuses.Approved, RaisedByUserId = w.AdminUserId, CreatedAt = w.Now, SubmittedAt = w.Now,
        };
        var line = new DutyIndentLine
        {
            IndentId = indent.Id, LineNo = 1, ItemTypeId = w.Core.Rifle.Id, PersonId = w.Core.Rifleman.Id, RequestedQuantity = 2, ApprovedQuantity = 2,
        };
        context.AddRange(indent, line);
        await context.SaveChangesAsync(Ct);
        return (user, indent.Id, line.Id);
    }

    [Fact]
    public async Task The_duty_service_route_refuses_an_item_in_an_open_flow_and_creates_no_issue_line_or_movement()
    {
        using var w = await WorkflowWorld.CreateAsync();
        var inFlow = await w.RegisterRifleAsync("RT-1");
        await w.ReceiveAsync(w.Rifle(inFlow));
        await OpenFlowAsync(w, inFlow);
        var (user, indentId, lineId) = await ApprovedIndentAsync(w);
        var before = await SnapAsync(w);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => w.As<DutyService, DutyIssuePrepared>(user,
            s => s.PrepareIssueAsync(new PrepareDutyIssue(indentId, w.Core.Store.Id, [new PrepareDutyIssueLine(lineId, inFlow, null)]), Ct)));

        Assert.Equal(OpenRepairFlowGuard.PostingErrorCode, refused.Code);
        await using var context = w.Host.NewContext();
        Assert.Empty(await context.DutyIssueLines.AsNoTracking().ToListAsync(Ct));
        Assert.Equal(before, await SnapAsync(w));   // transaction rolled back: no draft document, no ledger, no holding change
    }

    [Fact]
    public async Task The_duty_service_route_still_prepares_an_item_that_is_not_in_a_flow()
    {
        using var w = await WorkflowWorld.CreateAsync();
        var inFlow = await w.RegisterRifleAsync("RT-2A");
        var free = await w.RegisterRifleAsync("RT-2B");
        await w.ReceiveAsync(w.Rifle(inFlow), w.Rifle(free));
        await OpenFlowAsync(w, inFlow);
        var (user, indentId, lineId) = await ApprovedIndentAsync(w);

        var prepared = await w.As<DutyService, DutyIssuePrepared>(user,
            s => s.PrepareIssueAsync(new PrepareDutyIssue(indentId, w.Core.Store.Id, [new PrepareDutyIssueLine(lineId, free, null)]), Ct));

        Assert.Single(prepared.IssueLineIds);
        await using var context = w.Host.NewContext();
        Assert.Equal(free, Assert.Single(await context.DutyIssueLines.AsNoTracking().ToListAsync(Ct)).SerializedItemId);
    }

    [Fact]
    public async Task The_training_route_cannot_be_fed_a_duty_out_for_an_item_in_an_open_flow()
    {
        using var w = await WorkflowWorld.CreateAsync();
        var rifle = await w.RegisterRifleAsync("RT-3");
        await w.ReceiveAsync(w.Rifle(rifle));
        await OpenFlowAsync(w, rifle);
        var trainer = await w.Host.CreateUserWithGrantAsync("trainer-rt", w.Core.Battalion.Id, true, [PermissionCatalog.TrainingRecord]);
        var firing = await w.As<TrainingService, Guid>(trainer, s => s.StartAsync(w.Core.Battalion.Id, w.Now, "Route firing", "Route order", Ct));
        var duty = new CreateDocument(DocumentKinds.DutyOut, w.Core.Battalion.Id, w.Earlier, [w.Rifle(rifle) with { PersonId = w.Core.Rifleman.Id }], FromStoreId: w.Core.Store.Id);
        var draft = await w.Run<DocumentService, DocumentCreated>(s => s.CreateAsync(duty, Ct));
        var before = await SnapAsync(w);

        var submit = await Assert.ThrowsAsync<BusinessRuleException>(() => w.Run<DocumentService, SubmissionResult>(s => s.SubmitAsync(draft.DocumentId, Ct)));
        var link = await Assert.ThrowsAsync<BusinessRuleException>(() => w.As<TrainingService, bool>(trainer, async s => { await s.LinkIssueAsync(firing, draft.DocumentId, Ct); return true; }));

        Assert.Equal(OpenRepairFlowGuard.PostingErrorCode, submit.Code);   // the DUTY_OUT cannot post
        Assert.NotNull(link);                                              // so the firing cannot be linked to it (only a POSTED DUTY_OUT links)
        Assert.NotEqual(DocumentStatuses.Posted, (await w.DocumentAsync(draft.DocumentId)).StatusCode);
        Assert.Equal(before, await SnapAsync(w));
    }
}
