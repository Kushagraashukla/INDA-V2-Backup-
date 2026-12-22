using Inventory.Application.Modules.Maintenance;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.DataAccess;

/// <summary>Read-only access to repair-dispatch rows for the shared repair-leg lookup (W4 Phase 4, first step).</summary>
internal sealed class RepairLegData(InventoryDbContext db) : IRepairLegData
{
    public async Task<IReadOnlyList<RepairLegRow>> GetRowsByDispatchDocumentAsync(Guid documentId, CancellationToken cancellationToken) =>
        await db.RepairDispatches.AsNoTracking()
            .Where(d => d.DispatchDocumentId == documentId)
            .Join(db.RepairFlows.AsNoTracking(), d => d.FlowId, f => f.Id,
                (d, f) => new RepairLegRow(
                    d.Id, d.DispatchDocumentId, d.LegCode, d.StatusCode, f.Id, f.SerializedItemId, f.ClosedAt, d.ApprovalRequestId,
                    db.ApprovalRequests.Where(a => a.Id == d.ApprovalRequestId).Select(a => a.StatusCode).FirstOrDefault()))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
}
