using Inventory.Application.Common.Abstractions;
using Inventory.Application.Common.Errors;
using Inventory.Application.Modules.Approvals;
using Inventory.Application.Modules.Maintenance;
using Inventory.Domain.Modules.Approvals;
using Inventory.Domain.Modules.Inventory;
using Inventory.Domain.Modules.Maintenance;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.IntegrationTests.Application.Workflows;

/// <summary>
/// W4 Phase 2: the repair flow service. It opens a flow for an item with an open maintenance case, behind an access gate that
/// refuses everyone by default (decision D12 A, the W3 precedent). Stage codes are internal placeholders. Nothing here assumes an
/// Army decision (PD-01 roles, PD-03 flagging code, PD-04 return ordering all stay pending); the existing report and open-case
/// methods are not changed and legacy cases stay valid without a flow (D15, option B).
/// </summary>
public sealed class RepairFlowServiceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class AllowGate : IRepairAccessGate
    {
        public Task DemandOpenFlowAsync(Guid caseId, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private static async Task<(WorkflowWorld W, Guid Item, Guid Defect, Guid Case)> CaseAsync(string serial)
    {
        var w = await WorkflowWorld.CreateAsync();
        var item = await w.RegisterRifleAsync(serial);
        await w.ReceiveAsync(w.Rifle(item));
        var defect = await w.Run<MaintenanceService, Guid>(s => s.ReportDefectAsync(new ReportDefect(item, "repair flow test", w.Earlier, DefectSources.Other), Ct));
        var maintenanceCase = await w.Run<MaintenanceService, Guid>(s => s.OpenCaseAsync(item, [defect], Ct));
        return (w, item, defect, maintenanceCase);
    }

    private static Task<RepairFlowOpened> OpenAsync(WorkflowWorld w, Guid caseId) =>
        w.Host.RunAsync<IServiceProvider, RepairFlowOpened>(sp => ActivatorUtilities.CreateInstance<RepairFlowService>(sp, new AllowGate()).OpenFlowAsync(caseId, Ct));

    private static async Task<long> CountAsync(WorkflowWorld w, string table) =>
        Convert.ToInt64((await w.Host.Database.QueryAsync($"SELECT count(*) AS n FROM {table};", Ct)).Single()["n"], System.Globalization.CultureInfo.InvariantCulture);

    private static async Task SetServiceabilityAsync(WorkflowWorld w, Guid item, string code)
    {
        await using var context = w.Host.NewContext();
        (await context.SerializedItems.SingleAsync(s => s.Id == item, Ct)).ServiceabilityCode = code;
        await context.SaveChangesAsync(Ct);
    }

    private static async Task<string> ServiceabilityAsync(WorkflowWorld w, Guid item)
    {
        await using var context = w.Host.NewContext();
        return await context.SerializedItems.AsNoTracking().Where(s => s.Id == item).Select(s => s.ServiceabilityCode).SingleAsync(Ct);
    }

    [Fact]
    public async Task The_default_gate_refuses_everyone_and_nothing_is_written()
    {
        var (w, item, _, caseId) = await CaseAsync("RF-1");
        using var _w = w;

        // Resolved from the real container: the only registered gate is the pending-approval one.
        await Assert.ThrowsAsync<AccessDeniedException>(() => w.Run<RepairFlowService, RepairFlowOpened>(s => s.OpenFlowAsync(caseId, Ct)));

        Assert.Equal(0, await CountAsync(w, "mnt_repair_flow"));
        Assert.Equal(0, await CountAsync(w, "mnt_repair_flow_defect"));
        Assert.Equal(0, await CountAsync(w, "mnt_repair_stage_history"));
        Assert.Equal(Serviceabilities.UnderMaintenance, await ServiceabilityAsync(w, item));
    }

    [Fact]
    public async Task Opening_a_flow_writes_the_flow_the_defect_link_and_the_first_history_row_in_one_step()
    {
        var (w, item, defect, caseId) = await CaseAsync("RF-2");
        using var _w = w;

        var opened = await OpenAsync(w, caseId);

        Assert.Equal((item, caseId, RepairFlowStages.Opened, 1), (opened.SerializedItemId, opened.CaseId, opened.StageCode, opened.LinkedDefects));
        await using var context = w.Host.NewContext();
        var flow = await context.RepairFlows.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((opened.FlowId, item, caseId, RepairFlowStages.Opened, w.AdminUserId), (flow.Id, flow.SerializedItemId, flow.CaseId, flow.StageCode, flow.OpenedByUserId));
        Assert.Null(flow.ClosedAt);
        Assert.Equal(defect, (await context.RepairFlowDefects.AsNoTracking().SingleAsync(Ct)).DefectId);
        var history = await context.RepairStageHistories.AsNoTracking().SingleAsync(Ct);
        Assert.Equal((flow.Id, 1, (string?)null, RepairFlowStages.Opened), (history.FlowId, history.Seq, history.FromStage, history.ToStage));

        // The existing maintenance records are untouched: the case and its defect keep their state, the item keeps its blocking code.
        Assert.Equal(CaseStatuses.Open, (await context.MaintenanceCases.AsNoTracking().SingleAsync(c => c.Id == caseId, Ct)).StatusCode);
        Assert.Equal(DefectStatuses.InMaintenance, (await context.Defects.AsNoTracking().SingleAsync(d => d.Id == defect, Ct)).StatusCode);
        Assert.Equal(Serviceabilities.UnderMaintenance, await ServiceabilityAsync(w, item));
    }

    [Theory]
    [InlineData(Serviceabilities.Serviceable, Serviceabilities.UnderMaintenance)]
    [InlineData(Serviceabilities.UnderMaintenance, Serviceabilities.UnderMaintenance)]
    [InlineData(Serviceabilities.Unserviceable, Serviceabilities.Unserviceable)]
    public async Task Only_a_serviceable_item_takes_the_blocking_code_and_unserviceable_is_never_downgraded(string before, string after)
    {
        var (w, item, _, caseId) = await CaseAsync("RF-3-" + before);
        using var _w = w;
        await SetServiceabilityAsync(w, item, before);

        await OpenAsync(w, caseId);

        Assert.Equal(after, await ServiceabilityAsync(w, item));
        Assert.Equal(1, await CountAsync(w, "mnt_repair_flow"));
    }

    [Fact]
    public async Task One_open_flow_per_item_and_a_failed_call_writes_nothing()
    {
        var (w, item, _, caseId) = await CaseAsync("RF-4");
        using var _w = w;
        await OpenAsync(w, caseId);

        var again = await Assert.ThrowsAsync<BusinessRuleException>(() => OpenAsync(w, caseId));

        Assert.Equal("rpr.flow.already_open", again.Code);
        Assert.Equal(1, await CountAsync(w, "mnt_repair_flow"));
        Assert.Equal(1, await CountAsync(w, "mnt_repair_flow_defect"));
        Assert.Equal(1, await CountAsync(w, "mnt_repair_stage_history"));
        Assert.Equal(Serviceabilities.UnderMaintenance, await ServiceabilityAsync(w, item));
    }

    [Fact]
    public async Task An_unknown_case_and_a_defect_already_in_a_flow_are_refused()
    {
        var (w, item, defect, caseId) = await CaseAsync("RF-5");
        using var _w = w;

        await Assert.ThrowsAnyAsync<Exception>(() => OpenAsync(w, Guid.NewGuid()));   // unknown case

        // A defect already linked to an earlier (closed) flow cannot join a new one (a defect belongs to at most one flow).
        var closed = new RepairFlow { SerializedItemId = item, StageCode = "PLACEHOLDER_STAGE", CaseId = caseId, OpenedAt = w.Now, OpenedByUserId = w.AdminUserId, ClosedAt = w.Now, CloseOutcomeCode = "PLACEHOLDER_OUTCOME" };
        await using (var context = w.Host.NewContext())
        {
            context.AddRange(closed, new RepairFlowDefect { FlowId = closed.Id, DefectId = defect });
            await context.SaveChangesAsync(Ct);
        }

        var linked = await Assert.ThrowsAsync<BusinessRuleException>(() => OpenAsync(w, caseId));
        Assert.Equal("rpr.flow.defect_linked", linked.Code);
        Assert.Equal(1, await CountAsync(w, "mnt_repair_flow"));   // only the closed one
    }

    private static async Task AssertNoFlowRecordsAsync(WorkflowWorld w)
    {
        Assert.Equal(0, await CountAsync(w, "mnt_repair_flow"));
        Assert.Equal(0, await CountAsync(w, "mnt_repair_flow_defect"));
        Assert.Equal(0, await CountAsync(w, "mnt_repair_stage_history"));
    }

    private static async Task<(string Case, string Defect, string Serviceability)> SnapshotAsync(WorkflowWorld w, Guid caseId, Guid defect, Guid item)
    {
        await using var context = w.Host.NewContext();
        return (
            (await context.MaintenanceCases.AsNoTracking().SingleAsync(c => c.Id == caseId, Ct)).StatusCode,
            (await context.Defects.AsNoTracking().SingleAsync(d => d.Id == defect, Ct)).StatusCode,
            await ServiceabilityAsync(w, item));
    }

    [Fact]
    public async Task A_case_closed_not_rectifiable_is_refused_stays_unchanged_and_gets_no_flow()
    {
        var (w, item, defect, caseId) = await CaseAsync("RF-C1");
        using var _w = w;
        await w.Run<MaintenanceService>(s => s.CloseNotRectifiableAsync(caseId, "Beyond repair", Ct));
        var before = await SnapshotAsync(w, caseId, defect, item);
        Assert.Equal((CaseStatuses.ClosedNotRectifiable, DefectStatuses.NotRectifiable, Serviceabilities.Unserviceable), before);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => OpenAsync(w, caseId));

        Assert.Equal("rpr.flow.case_not_open", refused.Code);
        Assert.Equal(before, await SnapshotAsync(w, caseId, defect, item));
        await AssertNoFlowRecordsAsync(w);
    }

    [Fact]
    public async Task A_case_closed_serviceable_by_approval_is_refused_stays_unchanged_and_gets_no_flow()
    {
        var (w, item, defect, caseId) = await CaseAsync("RF-C2");
        using var _w = w;
        await w.RequireApprovalAsync(ApprovalActions.ReturnToService);
        var requestId = await w.Run<MaintenanceService, Guid>(s => s.RequestReturnToServiceAsync(caseId, "Repaired", Ct));
        await w.As<ApprovalService, string>(w.CheckerUserId, s => s.DecideAsync(requestId, true, null, Ct));
        var before = await SnapshotAsync(w, caseId, defect, item);
        Assert.Equal((CaseStatuses.ClosedServiceable, DefectStatuses.Rectified, Serviceabilities.Serviceable), before);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => OpenAsync(w, caseId));

        Assert.Equal("rpr.flow.case_not_open", refused.Code);
        Assert.Equal(before, await SnapshotAsync(w, caseId, defect, item));
        await AssertNoFlowRecordsAsync(w);
    }

    /// <summary>No service in the code base sets CANCELLED (only the schema allows it), so the case is put in that state directly.</summary>
    [Fact]
    public async Task A_cancelled_case_is_refused_stays_unchanged_and_gets_no_flow()
    {
        var (w, item, defect, caseId) = await CaseAsync("RF-C3");
        using var _w = w;
        await using (var context = w.Host.NewContext())
        {
            (await context.MaintenanceCases.SingleAsync(c => c.Id == caseId, Ct)).StatusCode = CaseStatuses.Cancelled;
            await context.SaveChangesAsync(Ct);
        }

        var before = await SnapshotAsync(w, caseId, defect, item);
        Assert.Equal(CaseStatuses.Cancelled, before.Case);

        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => OpenAsync(w, caseId));

        Assert.Equal("rpr.flow.case_not_open", refused.Code);
        Assert.Equal(before, await SnapshotAsync(w, caseId, defect, item));
        await AssertNoFlowRecordsAsync(w);
    }

    [Fact]
    public async Task Existing_maintenance_methods_still_work_without_a_flow_and_never_create_one()
    {
        var (w, _, _, caseId) = await CaseAsync("RF-6");
        using var _w = w;

        // Legacy path (D15 option B): a case is opened, worked on and recorded with no flow at all.
        await w.Run<MaintenanceService>(s => s.AddCaseEntryAsync(caseId, w.Earlier, null, "administrative note", Ct));

        Assert.Equal(0, await CountAsync(w, "mnt_repair_flow"));
        await using var context = w.Host.NewContext();
        Assert.Equal(CaseStatuses.InProgress, (await context.MaintenanceCases.AsNoTracking().SingleAsync(c => c.Id == caseId, Ct)).StatusCode);
    }
}
