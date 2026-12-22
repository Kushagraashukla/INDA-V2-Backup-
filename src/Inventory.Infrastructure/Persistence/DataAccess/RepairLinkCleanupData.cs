using System.Data.Common;
using Inventory.Application.Modules.Maintenance;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.DataAccess;

/// <summary>
/// Link cleanup of repair-dispatch rows after a reversal (W4 TD-25 / D-03 limited Prototype B). Each write is one conditional statement
/// inside the caller's transaction: the live-leg conflict is detected in the statement's own WHERE clause, so it updates nothing instead of
/// raising. A database error in one statement is swallowed here (SQLite aborts only that statement, the transaction continues), so cleanup
/// can never fail or roll back the reversal. Writes bypass <c>SaveChanges</c>, so the row version is incremented explicitly.
/// </summary>
internal sealed class RepairLinkCleanupData(InventoryDbContext db) : IRepairLinkCleanupData
{
    private const string Authorised = "AUTHORISED";

    public async Task<IReadOnlyList<Guid>> FindRowIdsByReceiptDocumentAsync(Guid documentId, CancellationToken cancellationToken) =>
        await db.RepairDispatches.AsNoTracking().Where(d => d.ReceiptDocumentId == documentId).Select(d => d.Id).ToListAsync(cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<Guid>> FindRowIdsByDispatchDocumentAsync(Guid documentId, CancellationToken cancellationToken) =>
        await db.RepairDispatches.AsNoTracking().Where(d => d.DispatchDocumentId == documentId).Select(d => d.Id).ToListAsync(cancellationToken).ConfigureAwait(false);

    public async Task<bool> TryClearReceiptLinkAsync(Guid rowId, Guid receiptDocumentId, CancellationToken cancellationToken)
    {
        try
        {
            var changed = await db.RepairDispatches
                .Where(d => d.Id == rowId && d.ReceiptDocumentId == receiptDocumentId
                    && (d.StatusCode != Authorised
                        || !db.RepairDispatches.Any(o => o.FlowId == d.FlowId && o.Id != d.Id && o.StatusCode == Authorised && o.ReceiptDocumentId == null)))
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.ReceiptDocumentId, (Guid?)null).SetProperty(d => d.RowVersion, d => d.RowVersion + 1), cancellationToken)
                .ConfigureAwait(false);
            return changed > 0;
        }
        catch (DbException)
        {
            return false;
        }
    }

    public async Task<bool> TryClearDispatchLinkAsync(Guid rowId, Guid dispatchDocumentId, CancellationToken cancellationToken)
    {
        try
        {
            var changed = await db.RepairDispatches
                .Where(d => d.Id == rowId && d.DispatchDocumentId == dispatchDocumentId)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.DispatchDocumentId, (Guid?)null).SetProperty(d => d.RowVersion, d => d.RowVersion + 1), cancellationToken)
                .ConfigureAwait(false);
            return changed > 0;
        }
        catch (DbException)
        {
            return false;
        }
    }
}
