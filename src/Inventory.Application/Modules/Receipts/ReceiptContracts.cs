namespace Inventory.Application.Modules.Receipts;

public sealed record ExpectedReceiptLineInput(Guid ItemTypeId, int ExpectedQuantity, string? ExpectedSerials, string? DocumentReference);

public sealed record CreateExpectedReceipt(
    Guid UnitId,
    Guid StoreId,
    string ReceiptTypeCode,
    DateOnly ExpectedOn,
    Guid? ConsignorUnitId,
    string? ConsignorName,
    string AuthorityReference,
    DateOnly AuthorityDate,
    string? Remarks,
    IReadOnlyList<ExpectedReceiptLineInput> Lines);

public sealed record BoardMemberInput(string RoleLabel, Guid? AppointmentId, Guid? PersonId, bool IsMandatory);

public sealed record SetReceivingBoard(Guid UnitId, string OrderReference, DateOnly EffectiveFrom, IReadOnlyList<BoardMemberInput> Members);

public sealed record RecordReceiptCheck(string CheckCode, string ResultCode, string? Remarks);

public sealed record ReceiptListFilter(Guid UnitId, string? StatusCode = null, string? ReceiptTypeCode = null, string? Text = null);

public sealed record ReceiptListItem(
    Guid Id, string ReceiptNumber, string ReceiptTypeCode, string StatusCode, string Stage, DateOnly ExpectedOn,
    string Consignor, string AuthorityReference, int LineCount, int ExpectedQuantity, string? NextResponsible);

public sealed record ReceiptLineView(Guid Id, int LineNo, Guid ItemTypeId, string ItemCode, string Nomenclature, string TrackingModeCode, int ExpectedQuantity, string? ExpectedSerials, string? DocumentReference);

public sealed record ReceiptBoardMemberView(Guid Id, string RoleLabel, Guid PersonId, string PersonName, string PersonnelNumber, bool IsMandatory, DateTime? ParticipatedAt, string? Remarks);

public sealed record ReceiptCheckView(string CheckCode, string ResultCode, string? Remarks, string CheckedBy, DateTime CheckedAt);

public sealed record BoardSettingView(Guid Id, string OrderReference, DateOnly EffectiveFrom, DateOnly? EffectiveTo, IReadOnlyList<BoardSettingMemberView> Members);

public sealed record BoardSettingMemberView(string RoleLabel, Guid? AppointmentId, string? AppointmentName, Guid? PersonId, string? PersonName, bool IsMandatory);

/// <summary>Everything the receipt workspace shows. <see cref="Stage"/> is one of the BPF stages; <see cref="Blockers"/> say why the next step cannot be taken yet.</summary>
public sealed record ReceiptDetail(
    Guid Id,
    string ReceiptNumber,
    string ReceiptTypeCode,
    string StatusCode,
    string Stage,
    Guid UnitId,
    string UnitName,
    Guid StoreId,
    string StoreName,
    DateOnly ExpectedOn,
    string Consignor,
    string AuthorityReference,
    DateOnly AuthorityDate,
    string? Remarks,
    DateTime CreatedAt,
    string CreatedBy,
    DateTime? CertifiedAt,
    string? CertifiedBy,
    Guid? DocumentId,
    string? NextResponsible,
    BoardSettingView? Board,
    IReadOnlyList<ReceiptLineView> Lines,
    IReadOnlyList<ReceiptBoardMemberView> Members,
    IReadOnlyList<ReceiptCheckView> Checks,
    IReadOnlyList<string> Blockers,
    IReadOnlyList<string> Actions,
    string? CancelReason = null,
    DateTime? AcceptedAt = null,
    string? AcceptedBy = null,
    DateTime? CustodyAt = null,
    string? CustodyBy = null,
    IReadOnlyList<ReceiptDiscrepancyView>? Discrepancies = null);

/// <summary>A discrepancy raised while the Quartermaster accepted the receipt (short or excess supply).</summary>
public sealed record ReceiptDiscrepancyView(
    Guid DiscrepancyId, string DiscrepancyNumber, string TypeCode, string StatusCode, Guid ItemTypeId, string Nomenclature,
    string? SerialNumber, string? AssetId, int QuantityDifference);

public sealed record AcceptReceipt(string? Remarks);

public sealed record TakeCustody(string? Remarks);

/// <summary>What accepting did: quantities taken into the account, and the discrepancies raised for the rest.</summary>
public sealed record ReceiptAcceptResult(int AcceptedQuantity, int ShortQuantity, int ExcessQuantity, int DiscrepancyCount);

/// <summary>What accepting would do, from the voucher as it stands (quantities per item type; the same rule the service applies).</summary>
public sealed record AcceptancePreview(int AcceptedQuantity, int ShortQuantity, int ExcessQuantity);

/// <summary>One line of the receipt voucher as the Kote NCO enters it: what physically arrived. Serialized items: one line per item (quantity 1).</summary>
public sealed record VoucherLineInput(Guid ItemTypeId, int Quantity, string? SerialNumber, string? ChcNumber, string? ManufacturerSerial, string? LotNumber, string? Remarks);

public sealed record SaveReceiptVoucher(IReadOnlyList<VoucherLineInput> Lines);

public sealed record VoucherLineView(
    int LineNo, Guid ItemTypeId, string ItemCode, string Nomenclature, string TrackingModeCode, int Quantity, Guid? SerializedItemId, string? SerialNumber,
    string? AssetId, string? ChcNumber, string? ManufacturerSerial, string? LotNumber, string? Remarks);

/// <summary>Expected against physically entered quantity for one item type (a type that was not expected has Expected 0).</summary>
public sealed record VoucherComparisonRow(Guid ItemTypeId, string Nomenclature, int Expected, int Received);

public sealed record ReceiptVoucherView(
    Guid? DocumentId, string? DocumentNumber, string? DocumentStatus, bool CanEdit,
    IReadOnlyList<VoucherLineView> Lines, IReadOnlyList<VoucherComparisonRow> Comparison, AcceptancePreview? Preview = null);

/// <summary>
/// The acceptance rule (Workflow 5, "short or excess supply: the receipt completes only for what matches; the rest is a discrepancy"):
/// per item type, the quantity taken into the account is the smaller of the expected and the entered quantity.
/// </summary>
public static class ReceiptAcceptanceRules
{
    public static AcceptancePreview Preview(IEnumerable<VoucherComparisonRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        int accepted = 0, shortQty = 0, excess = 0;
        foreach (var row in rows)
        {
            accepted += Math.Min(row.Expected, row.Received);
            shortQty += Math.Max(row.Expected - row.Received, 0);
            excess += Math.Max(row.Received - row.Expected, 0);
        }

        return new AcceptancePreview(accepted, shortQty, excess);
    }
}

public static class ReceiptStages
{
    public const string ExpectedReceipt = "EXPECTED_RECEIPT";
    public const string BoardVerification = "BOARD_VERIFICATION";
    public const string DraftVoucher = "DRAFT_VOUCHER";
    public const string QmAcceptance = "QM_ACCEPTANCE";
    public const string KoteCustody = "KOTE_CUSTODY";
    public const string Completed = "COMPLETED";
    public const string Cancelled = "CANCELLED";
}

/// <summary>Actions the current user may take on a receipt now (the screen shows only these; the service enforces them again).</summary>
public static class ReceiptActions
{
    public const string RecordCheck = "RECORD_CHECK";
    public const string Participate = "PARTICIPATE";
    public const string Certify = "CERTIFY";
    public const string AssignBoard = "ASSIGN_BOARD";
    public const string PrepareVoucher = "PREPARE_VOUCHER";
    public const string CompleteVoucher = "COMPLETE_VOUCHER";
    public const string Accept = "ACCEPT";
    public const string TakeCustody = "TAKE_CUSTODY";
    public const string Cancel = "CANCEL";
}
