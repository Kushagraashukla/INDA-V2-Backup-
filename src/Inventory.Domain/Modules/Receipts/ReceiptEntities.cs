namespace Inventory.Domain.Modules.Receipts;

/// <summary>
/// Expected receipt (table <c>rcp_expected_receipt</c>, Workflow 5 step 1): the Quartermaster's record that items are about to arrive on a stated authority.
/// It carries the workflow state; the stock itself still moves only through the ordinary RECEIPT document (<see cref="DocumentId"/>).
/// </summary>
public sealed class ExpectedReceipt
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    /// <summary><c>ERC-yyyy-nnnn</c>.</summary>
    public required string ReceiptNumber { get; set; }

    /// <summary>Receiving unit.</summary>
    public Guid UnitId { get; set; }

    /// <summary>Store the items are to be received into.</summary>
    public Guid StoreId { get; set; }

    public required string ReceiptTypeCode { get; set; }

    public DateOnly ExpectedOn { get; set; }

    /// <summary>Sending unit (inter-unit transfer, workshop return) when it is a unit of this installation.</summary>
    public Guid? ConsignorUnitId { get; set; }

    /// <summary>Supplier, workshop or sending unit named on the document, when not a unit of this installation.</summary>
    public string? ConsignorName { get; set; }

    /// <summary>Supply order, transfer order or workshop return note number.</summary>
    public required string AuthorityReference { get; set; }

    public DateOnly AuthorityDate { get; set; }

    public string StatusCode { get; set; } = ReceiptStatuses.Expected;

    /// <summary>The board configuration this receipt's board was taken from (the members themselves are copied: <see cref="BoardMember"/>).</summary>
    public Guid? BoardSettingId { get; set; }

    public Guid? CertifiedByUserId { get; set; }

    public DateTime? CertifiedAt { get; set; }

    /// <summary>The RECEIPT transaction document prepared by the Kote NCO (step 3).</summary>
    public Guid? DocumentId { get; set; }

    public string? CancelReason { get; set; }

    /// <summary>Quartermaster's acceptance into the primary account (step 5): the RECEIPT document was posted on the board's certificate.</summary>
    public Guid? AcceptedByUserId { get; set; }

    public DateTime? AcceptedAt { get; set; }

    /// <summary>Kote JCO's taking of custody (step 6): the user who recorded it and the person they are.</summary>
    public Guid? CustodyByUserId { get; set; }

    public Guid? CustodyPersonId { get; set; }

    public DateTime? CustodyAt { get; set; }

    public string? Remarks { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public long RowVersion { get; set; } = 1;
}

/// <summary>What is expected: an item type and quantity, with serials when the authority lists them (table <c>rcp_expected_receipt_line</c>).</summary>
public sealed class ExpectedReceiptLine
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid ReceiptId { get; set; }

    public int LineNo { get; set; }

    public Guid ItemTypeId { get; set; }

    public int ExpectedQuantity { get; set; }

    /// <summary>Serial numbers the document lists, free text, only when it lists them.</summary>
    public string? ExpectedSerials { get; set; }

    public string? DocumentReference { get; set; }
}

/// <summary>
/// The Receiving Board for a unit, as ordered by the commanding officer (table <c>rcp_board_setting</c>). A new setting ends the previous one;
/// old settings stay as the configuration history. Receipts copy the members when they are created, so later changes never touch them.
/// </summary>
public sealed class BoardSetting
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid UnitId { get; set; }

    /// <summary>The commanding officer's order that confirms this composition.</summary>
    public required string OrderReference { get; set; }

    public DateOnly EffectiveFrom { get; set; }

    public DateOnly? EffectiveTo { get; set; }

    public Guid CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; }

    public long RowVersion { get; set; } = 1;
}

/// <summary>A role on the board, filled by an appointment (whoever holds it) or by a named person (table <c>rcp_board_setting_member</c>).</summary>
public sealed class BoardSettingMember
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid SettingId { get; set; }

    /// <summary>Plain label shown on screen, e.g. "Quartermaster".</summary>
    public required string RoleLabel { get; set; }

    public Guid? AppointmentId { get; set; }

    public Guid? PersonId { get; set; }

    public bool IsMandatory { get; set; } = true;
}

/// <summary>A member of one receipt's board, copied from the setting at creation, with their own participation (table <c>rcp_receipt_board_member</c>).</summary>
public sealed class ReceiptBoardMember
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid ReceiptId { get; set; }

    public required string RoleLabel { get; set; }

    public Guid PersonId { get; set; }

    public bool IsMandatory { get; set; }

    public Guid? ParticipatedByUserId { get; set; }

    public DateTime? ParticipatedAt { get; set; }

    public string? Remarks { get; set; }
}

/// <summary>Result of one board check on a receipt (table <c>rcp_receipt_check</c>); one row per check.</summary>
public sealed class ReceiptCheck
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid ReceiptId { get; set; }

    public required string CheckCode { get; set; }

    public required string ResultCode { get; set; }

    public string? Remarks { get; set; }

    public Guid CheckedByUserId { get; set; }

    public DateTime CheckedAt { get; set; }
}

/// <summary>A discrepancy raised while accepting a receipt (table <c>rcp_receipt_discrepancy</c>): links the receipt to the ordinary discrepancy record.</summary>
public sealed class ReceiptDiscrepancy
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid ReceiptId { get; set; }

    public Guid DiscrepancyId { get; set; }
}

public static class ReceiptTypes
{
    public const string SupplyOrder = "SUPPLY_ORDER";
    public const string Transfer = "TRANSFER";
    public const string WorkshopReturn = "WORKSHOP_RETURN";

    public static IReadOnlyList<string> All { get; } = [SupplyOrder, Transfer, WorkshopReturn];
}

public static class ReceiptStatuses
{
    /// <summary>Registered by the Quartermaster; waiting for the board.</summary>
    public const string Expected = "EXPECTED";

    /// <summary>Board has checked and certified.</summary>
    public const string Certified = "CERTIFIED";

    /// <summary>Kote NCO has prepared the draft RECEIPT voucher.</summary>
    public const string Drafted = "DRAFTED";

    public const string Cancelled = "CANCELLED";

    public static IReadOnlyList<string> All { get; } = [Expected, Certified, Drafted, Cancelled];
}

public static class ReceiptCheckCodes
{
    public const string Documents = "DOCUMENTS";
    public const string ConsignorAuthority = "CONSIGNOR_AUTHORITY";
    public const string PhysicalItems = "PHYSICAL_ITEMS";

    public static IReadOnlyList<string> All { get; } = [Documents, ConsignorAuthority, PhysicalItems];
}

public static class ReceiptCheckResults
{
    public const string Pass = "PASS";
    public const string Fail = "FAIL";
    public const string NotApplicable = "NOT_APPLICABLE";

    public static IReadOnlyList<string> All { get; } = [Pass, Fail, NotApplicable];
}
