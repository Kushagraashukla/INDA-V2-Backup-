using Inventory.Application.Common.Abstractions;
using Inventory.Application.Common.Errors;
using Inventory.Application.Common.Security;

namespace Inventory.Application.Modules.Inventory;

/// <summary>
/// Individual Weapon Register and record. Read-only; same scope as stock: <c>inv.stock.view</c> on the unit that owns the item
/// (items that never entered stock need the catalogue permission). The audit tab additionally needs <c>aud.view</c>.
/// </summary>
public sealed class WeaponQueries(IWeaponData data, IAccessControl access)
{
    public const int MaxRows = 500;

    public async Task<IReadOnlyList<WeaponRow>> ListAsync(Guid ownerUnitId, string? text, Guid? itemTypeId, CancellationToken cancellationToken)
    {
        await access.DemandAsync(PermissionCatalog.StockView, ownerUnitId, cancellationToken).ConfigureAwait(false);
        return await data.ListAsync(ownerUnitId, string.IsNullOrWhiteSpace(text) ? null : text.Trim(), itemTypeId, cancellationToken).ConfigureAwait(false);
    }

    public async Task<WeaponRecord> GetAsync(Guid serializedItemId, CancellationToken cancellationToken)
    {
        var record = Guard.Found(await data.GetAsync(serializedItemId, cancellationToken).ConfigureAwait(false), "Weapon", serializedItemId);
        if (await data.ScopeUnitAsync(serializedItemId, cancellationToken).ConfigureAwait(false) is { } unitId)
        {
            await access.DemandAsync(PermissionCatalog.StockView, unitId, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await access.DemandInstallationWideAsync(PermissionCatalog.CatalogueManage, cancellationToken).ConfigureAwait(false);
        }

        IReadOnlyList<WeaponAuditEntry>? audit = null;
        try
        {
            await access.DemandInstallationWideAsync(PermissionCatalog.AuditView, cancellationToken).ConfigureAwait(false);
            audit = await data.AuditAsync(serializedItemId, cancellationToken).ConfigureAwait(false);
        }
        catch (AccessDeniedException)
        {
            // Audit stays hidden for roles without aud.view.
        }

        return record with { HolderPeriods = WeaponHistory.HolderPeriods(record.Movements), Audit = audit, HistoryLimitation = WeaponHistory.Limitation };
    }
}
