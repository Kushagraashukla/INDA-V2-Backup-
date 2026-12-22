using Inventory.Application.Modules.Maintenance;
using Inventory.Domain.Modules.Transactions;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.DataAccess;

/// <summary>Read-only projection of the repair legs for the consistency check (W4).</summary>
internal sealed class RepairLegConsistencyData(InventoryDbContext db) : IRepairLegConsistencyData
{
    public async Task<IReadOnlyList<RepairLegAudit>> GetLegsAsync(Guid? flowId, CancellationToken cancellationToken) =>
        await db.RepairDispatches.AsNoTracking()
            .Where(d => flowId == null || d.FlowId == flowId)
            .Select(d => new RepairLegAudit(
                d.Id, d.FlowId, d.StatusCode, d.ApprovalRequestId,
                db.ApprovalRequests.Where(a => a.Id == d.ApprovalRequestId).Select(a => a.StatusCode).FirstOrDefault(),
                d.DispatchDocumentId, d.ReceiptDocumentId,
                d.DispatchDocumentId != null && db.Documents.Any(r => r.ReversesDocumentId == d.DispatchDocumentId && r.StatusCode == DocumentStatuses.Posted),
                d.ReceiptDocumentId != null && db.Documents.Any(r => r.ReversesDocumentId == d.ReceiptDocumentId && r.StatusCode == DocumentStatuses.Posted),
                db.Documents.Where(x => x.Id == d.ReceiptDocumentId).Select(x => x.DispatchDocumentId).FirstOrDefault()))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
}
