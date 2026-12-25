namespace Inventory.Application.Modules.Inventory;

/// <summary>Row of the Individual Weapon Register: one serialized item currently held in a unit.</summary>
public sealed record WeaponRow(
    Guid Id,
    string? AssetId,
    Guid ItemTypeId,
    string ItemCode,
    string Nomenclature,
    string SerialNumber,
    string? ChcNumber,
    string ChargeStatusCode,
    string ServiceabilityCode,
    string StoreName,
    string PresenceCode,
    string? HolderName,
    string? HolderNumber);

/// <summary>Everything about one individually tracked item. Facts only: nothing here is inferred or back-filled.</summary>
public sealed record WeaponRecord(
    WeaponIdentity Identity,
    IReadOnlyList<WeaponIdentifier> OtherIdentifiers,
    IReadOnlyList<WeaponPosition> Current,
    IReadOnlyList<WeaponHolderPeriod> HolderPeriods,
    IReadOnlyList<WeaponMovement> Movements,
    IReadOnlyList<WeaponMaintenanceEntry> Maintenance,
    IReadOnlyList<WeaponInspectionEntry> Inspections,
    IReadOnlyList<WeaponAuditEntry>? Audit,
    string HistoryLimitation);

public sealed record WeaponIdentity(
    Guid Id,
    string? AssetId,
    Guid ItemTypeId,
    string ItemCode,
    string Nomenclature,
    string CategoryName,
    string? Manufacturer,
    string? Calibre,
    string? Description,
    string SerialNumber,
    string? ChcNumber,
    string? ManufacturerSerial,
    string ChargeStatusCode,
    string ServiceabilityCode,
    string? Remarks);

public sealed record WeaponIdentifier(string TypeName, string Value);

/// <summary>Where the item is now (from the holdings projection).</summary>
public sealed record WeaponPosition(
    string OwnerUnitName,
    string StoreName,
    string PresenceCode,
    string? CustodianName,
    string? AssignedPersonName,
    string? AssignedPersonNumber,
    string? AssignedTeamName);

/// <summary>
/// A stretch of time the item was assigned to one person or team, taken from two posted ledger entries.
/// <see cref="To"/> is null while the assignment is still current.
/// </summary>
public sealed record WeaponHolderPeriod(
    string HolderName,
    string? HolderNumber,
    bool IsTeam,
    DateTime From,
    string FromDocumentNumber,
    string FromDocumentKind,
    DateTime? To,
    string? ToDocumentNumber,
    string? ToDocumentKind);

/// <summary>One posted ledger entry of the item, oldest first.</summary>
public sealed record WeaponMovement(
    long EntrySeq,
    Guid DocumentId,
    string DocumentNumber,
    string DocumentKind,
    DateTime EffectiveAt,
    DateTime PostedAt,
    int Direction,
    string OwnerUnitName,
    string StoreName,
    string PresenceCode,
    string? AssignedPersonName,
    string? AssignedPersonNumber,
    string? AssignedTeamName);

public sealed record WeaponMaintenanceEntry(string Kind, string Number, DateTime At, string Status, string? Detail);

public sealed record WeaponInspectionEntry(string InspectionNumber, DateTime InspectedAt, string Result, string InspectionStatus, string? Remarks);

public sealed record WeaponAuditEntry(long EntryId, DateTime OccurredAt, string Actor, string Action, string? Reason);

public sealed record SetAssetPrefix(string Prefix);

public sealed record UpdateItemTypeDetails(string? Manufacturer, string? Calibre, string? Description);

public sealed record UpdateItemIdentification(string? ChcNumber, string? ManufacturerSerial);

public sealed record AssetPrefixResult(string Prefix, int AssetIdsAssigned);
