namespace Inventory.Domain.Modules.Inventory;

/// <summary>
/// Serialized item register (table <c>inv_serialized_item</c>, DATABASE_DESIGN T26).
/// The serial number changes only by posting an identifier-correction document (PD-15).
/// </summary>
public sealed class SerializedItem
{
    /// <summary>GUID v7 primary key.</summary>
    public Guid Id { get; set; } = Guid.CreateVersion7();

    /// <summary>Must reference a <see cref="TrackingModes.Serialized"/> item type.</summary>
    public Guid ItemTypeId { get; set; }

    /// <summary>Primary identifier as marked on the item; unique per item type, case-insensitive.</summary>
    public required string SerialNumber { get; set; }

    public string ChargeStatusCode { get; set; } = ChargeStatuses.Pending;

    public string ServiceabilityCode { get; set; } = Serviceabilities.Serviceable;

    public string? Remarks { get; set; }

    /// <summary>
    /// System-generated permanent Asset ID (<c>RFL/INS/000001</c>): the item type's <see cref="ItemType.AssetPrefix"/> plus a six-digit
    /// sequence. Assigned once by the backend, never changed (database trigger) and never reused. Null until the type has a prefix.
    /// </summary>
    public string? AssetId { get; set; }

    /// <summary>Cleaning/handling (CHC) number as marked on the item; optional, unique within the item type. Not the Asset ID.</summary>
    public string? ChcNumber { get; set; }

    /// <summary>Manufacturer's serial number as marked by the maker; optional. Not the Asset ID and not <see cref="SerialNumber"/>.</summary>
    public string? ManufacturerSerial { get; set; }

    /// <summary>Optimistic-concurrency token, incremented on every update.</summary>
    public long RowVersion { get; set; } = 1;
}
