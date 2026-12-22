using Inventory.Application.Modules.Maintenance;
using Inventory.Domain.Modules.Maintenance;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.DataAccess;

/// <summary>Persistence of the W4 repair dispatch legs (R-04/R-05).</summary>
internal sealed class RepairDispatchData(InventoryDbContext db) : IRepairDispatchData
{
    public void Add(object entity) => db.Add(entity);

    public Task<RepairFlow?> FindFlowAsync(Guid flowId, CancellationToken cancellationToken) =>
        db.RepairFlows.AsNoTracking().FirstOrDefaultAsync(x => x.Id == flowId, cancellationToken);

    public async Task<IReadOnlyList<RepairDispatch>> GetLegsAsync(Guid flowId, CancellationToken cancellationToken) =>
        await db.RepairDispatches.AsNoTracking().Where(x => x.FlowId == flowId).ToListAsync(cancellationToken).ConfigureAwait(false);

    public Task<RepairDispatch?> FindLegAsync(Guid dispatchId, CancellationToken cancellationToken) =>
        db.RepairDispatches.FirstOrDefaultAsync(x => x.Id == dispatchId, cancellationToken);

    public Task<string?> FindApprovalStatusAsync(Guid approvalRequestId, CancellationToken cancellationToken) =>
        db.ApprovalRequests.AsNoTracking().Where(x => x.Id == approvalRequestId).Select(x => (string?)x.StatusCode).FirstOrDefaultAsync(cancellationToken);

    public Task<bool> IsApprovalRequestUsedByALegAsync(Guid approvalRequestId, CancellationToken cancellationToken) =>
        db.RepairDispatches.AsNoTracking().AnyAsync(x => x.ApprovalRequestId == approvalRequestId, cancellationToken);

    public Task<bool> IsDispatchDocumentLinkedAsync(Guid documentId, CancellationToken cancellationToken) =>
        db.RepairDispatches.AsNoTracking().AnyAsync(x => x.DispatchDocumentId == documentId, cancellationToken);

    public Task<bool> IsReceiptDocumentLinkedAsync(Guid documentId, CancellationToken cancellationToken) =>
        db.RepairDispatches.AsNoTracking().AnyAsync(x => x.ReceiptDocumentId == documentId, cancellationToken);
}
