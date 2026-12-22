using Inventory.Application.Common.Abstractions;
using Inventory.Application.Modules.Approvals;
using Inventory.Application.Modules.Maintenance;
using Inventory.Domain.Modules.Approvals;
using Inventory.Domain.Modules.Inventory;
using Inventory.Domain.Modules.Maintenance;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Inventory.IntegrationTests.Application.Workflows;

/// <summary>
/// W4 IT-27 behaviour: an item under maintenance becomes SERVICEABLE only when another user approves the return to service.
/// Requesting it, having it rejected, closing the case as not rectifiable, or opening a repair flow never does. The textual
/// side of the rule (no other writer in the source) is pinned by <c>ServiceabilityWriteSiteTests</c> in the unit tests.
/// </summary>
public sealed class ServiceabilityWritePathBehaviourTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed class AllowGate : IRepairAccessGate
    {
        public Task DemandOpenFlowAsync(Guid caseId, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private static async Task<(WorkflowWorld W, Guid Item, Guid Case)> OpenCaseAsync(string serial)
    {
        var w = await WorkflowWorld.CreateAsync();
        var item = await w.RegisterRifleAsync(serial);
        await w.ReceiveAsync(w.Rifle(item));
        await w.RequireApprovalAsync(ApprovalActions.ReturnToService);
        var defect = await w.Run<MaintenanceService, Guid>(s => s.ReportDefectAsync(new ReportDefect(item, "write path test", w.Earlier, DefectSources.Other), Ct));
        var caseId = await w.Run<MaintenanceService, Guid>(s => s.OpenCaseAsync(item, [defect], Ct));
        return (w, item, caseId);
    }

    private static async Task<string> ServiceabilityAsync(WorkflowWorld w, Guid item)
    {
        await using var context = w.Host.NewContext();
        return await context.SerializedItems.AsNoTracking().Where(s => s.Id == item).Select(s => s.ServiceabilityCode).SingleAsync(Ct);
    }

    private static async Task<string> CaseStatusAsync(WorkflowWorld w, Guid caseId)
    {
        await using var context = w.Host.NewContext();
        return await context.MaintenanceCases.AsNoTracking().Where(c => c.Id == caseId).Select(c => c.StatusCode).SingleAsync(Ct);
    }

    [Fact]
    public async Task Opening_a_case_a_flow_and_requesting_return_to_service_do_not_make_the_item_serviceable()
    {
        var (w, item, caseId) = await OpenCaseAsync("WP-1");
        using var _ = w;
        Assert.Equal(Serviceabilities.UnderMaintenance, await ServiceabilityAsync(w, item));

        await w.Host.RunAsync<IServiceProvider, RepairFlowOpened>(sp => ActivatorUtilities.CreateInstance<RepairFlowService>(sp, new AllowGate()).OpenFlowAsync(caseId, Ct));
        Assert.Equal(Serviceabilities.UnderMaintenance, await ServiceabilityAsync(w, item));

        await w.Run<MaintenanceService, Guid>(s => s.RequestReturnToServiceAsync(caseId, "Repaired", Ct));

        Assert.Equal(CaseStatuses.AwaitingApproval, await CaseStatusAsync(w, caseId));
        Assert.Equal(Serviceabilities.UnderMaintenance, await ServiceabilityAsync(w, item));
    }

    [Fact]
    public async Task A_rejected_return_to_service_leaves_the_item_not_serviceable_and_the_case_back_in_progress()
    {
        var (w, item, caseId) = await OpenCaseAsync("WP-2");
        using var _ = w;
        var requestId = await w.Run<MaintenanceService, Guid>(s => s.RequestReturnToServiceAsync(caseId, "Repaired", Ct));

        await w.As<ApprovalService, string>(w.CheckerUserId, s => s.DecideAsync(requestId, false, "Not repaired", Ct));

        Assert.Equal(CaseStatuses.InProgress, await CaseStatusAsync(w, caseId));
        Assert.Equal(Serviceabilities.UnderMaintenance, await ServiceabilityAsync(w, item));
    }

    [Fact]
    public async Task Closing_a_case_as_not_rectifiable_makes_the_item_unserviceable_never_serviceable()
    {
        var (w, item, caseId) = await OpenCaseAsync("WP-3");
        using var _ = w;

        await w.Run<MaintenanceService>(s => s.CloseNotRectifiableAsync(caseId, "Beyond repair", Ct));

        Assert.Equal(CaseStatuses.ClosedNotRectifiable, await CaseStatusAsync(w, caseId));
        Assert.Equal(Serviceabilities.Unserviceable, await ServiceabilityAsync(w, item));
    }

    [Fact]
    public async Task Only_the_approval_by_another_user_makes_the_item_serviceable()
    {
        var (w, item, caseId) = await OpenCaseAsync("WP-4");
        using var _ = w;
        var requestId = await w.Run<MaintenanceService, Guid>(s => s.RequestReturnToServiceAsync(caseId, "Repaired", Ct));
        Assert.Equal(Serviceabilities.UnderMaintenance, await ServiceabilityAsync(w, item));

        await w.As<ApprovalService, string>(w.CheckerUserId, s => s.DecideAsync(requestId, true, null, Ct));

        Assert.Equal(CaseStatuses.ClosedServiceable, await CaseStatusAsync(w, caseId));
        Assert.Equal(Serviceabilities.Serviceable, await ServiceabilityAsync(w, item));
    }
}
