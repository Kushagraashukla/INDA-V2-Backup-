using Inventory.Application.Modules.Maintenance;
using Inventory.Domain.Modules.Maintenance;
using Microsoft.EntityFrameworkCore;

namespace Inventory.Infrastructure.Persistence.DataAccess;

/// <summary>Persistence of the W4 repair flow (Phase 2).</summary>
internal sealed class RepairFlowData(InventoryDbContext db) : IRepairFlowData
{
    public void Add(object entity) => db.Add(entity);

    public Task<RepairFlow?> FindOpenFlowForItemAsync(Guid serializedItemId, CancellationToken cancellationToken) =>
        db.RepairFlows.AsNoTracking().FirstOrDefaultAsync(x => x.SerializedItemId == serializedItemId && x.ClosedAt == null, cancellationToken);

    public async Task<IReadOnlySet<Guid>> GetItemIdsWithOpenFlowAsync(IReadOnlyCollection<Guid> serializedItemIds, CancellationToken cancellationToken)
    {
        var open = await db.RepairFlows.AsNoTracking()
            .Where(x => serializedItemIds.Contains(x.SerializedItemId) && x.ClosedAt == null)
            .Select(x => x.SerializedItemId)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return open.ToHashSet();
    }

    public async Task<IReadOnlySet<Guid>> GetLinkedDefectIdsAsync(IReadOnlyCollection<Guid> defectIds, CancellationToken cancellationToken)
    {
        var linked = await db.RepairFlowDefects.AsNoTracking()
            .Where(x => defectIds.Contains(x.DefectId))
            .Select(x => x.DefectId)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return linked.ToHashSet();
    }
}
