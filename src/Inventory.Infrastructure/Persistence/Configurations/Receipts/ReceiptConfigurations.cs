using Inventory.Domain.Modules.Identity;
using Inventory.Domain.Modules.Inventory;
using Inventory.Domain.Modules.Organization;
using Inventory.Domain.Modules.Personnel;
using Inventory.Domain.Modules.Reconciliation;
using Inventory.Domain.Modules.Receipts;
using Inventory.Domain.Modules.Transactions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Inventory.Infrastructure.Persistence.Configurations.Receipts;

/// <summary><c>rcp_expected_receipt</c> (Workflow 5).</summary>
internal sealed class ExpectedReceiptConfiguration : IEntityTypeConfiguration<ExpectedReceipt>
{
    public void Configure(EntityTypeBuilder<ExpectedReceipt> builder)
    {
        builder.ToTable("rcp_expected_receipt");
        builder.HasGuidPrimaryKey(e => e.Id);
        builder.Property(e => e.ReceiptNumber).HasTextColumn("receipt_number");
        builder.Property(e => e.UnitId).HasTextColumn("unit_id");
        builder.Property(e => e.StoreId).HasTextColumn("store_id");
        builder.Property(e => e.ReceiptTypeCode).HasTextColumn("receipt_type_code");
        builder.Property(e => e.ExpectedOn).HasTextColumn("expected_on");
        builder.Property(e => e.ConsignorUnitId).HasTextColumn("consignor_unit_id");
        builder.Property(e => e.ConsignorName).HasTextColumn("consignor_name");
        builder.Property(e => e.AuthorityReference).HasTextColumn("authority_reference");
        builder.Property(e => e.AuthorityDate).HasTextColumn("authority_date");
        builder.Property(e => e.StatusCode).HasTextColumn("status_code").HasDefaultValue(ReceiptStatuses.Expected).ValueGeneratedNever();
        builder.Property(e => e.BoardSettingId).HasTextColumn("board_setting_id");
        builder.Property(e => e.CertifiedByUserId).HasTextColumn("certified_by_user_id");
        builder.Property(e => e.CertifiedAt).HasUtcTimestampColumn("certified_at");
        builder.Property(e => e.DocumentId).HasTextColumn("document_id");
        builder.Property(e => e.CancelReason).HasTextColumn("cancel_reason");
        builder.Property(e => e.AcceptedByUserId).HasTextColumn("accepted_by_user_id");
        builder.Property(e => e.AcceptedAt).HasUtcTimestampColumn("accepted_at");
        builder.Property(e => e.CustodyByUserId).HasTextColumn("custody_by_user_id");
        builder.Property(e => e.CustodyPersonId).HasTextColumn("custody_person_id");
        builder.Property(e => e.CustodyAt).HasUtcTimestampColumn("custody_at");
        builder.Property(e => e.Remarks).HasTextColumn("remarks");
        builder.Property(e => e.CreatedByUserId).HasTextColumn("created_by_user_id");
        builder.Property(e => e.CreatedAt).HasUtcTimestampColumn("created_at");
        builder.Property(e => e.UpdatedAt).HasUtcTimestampColumn("updated_at");
        builder.HasRowVersion(e => e.RowVersion);

        builder.HasCodeCheck("receipt_type_code", ReceiptTypes.All);
        builder.HasCodeCheck("status_code", ReceiptStatuses.All);
        builder.HasCheck("authority_reference", "length(trim(authority_reference)) > 0");
        builder.HasCheck("consignor", "consignor_unit_id IS NOT NULL OR (consignor_name IS NOT NULL AND length(trim(consignor_name)) > 0)");
        builder.HasCheck("certified", "status_code IN ('EXPECTED','CANCELLED') OR (certified_at IS NOT NULL AND certified_by_user_id IS NOT NULL)");

        builder.HasRestrictedReference<ExpectedReceipt, Unit>(e => e.UnitId, "unit_id");
        builder.HasRestrictedReference<ExpectedReceipt, Store>(e => e.StoreId, "store_id");
        builder.HasRestrictedReference<ExpectedReceipt, Unit>(e => e.ConsignorUnitId, "consignor_unit_id");
        builder.HasRestrictedReference<ExpectedReceipt, BoardSetting>(e => e.BoardSettingId, "board_setting_id");
        builder.HasRestrictedReference<ExpectedReceipt, User>(e => e.CertifiedByUserId, "certified_by_user_id");
        builder.HasRestrictedReference<ExpectedReceipt, TransactionDocument>(e => e.DocumentId, "document_id");
        builder.HasRestrictedReference<ExpectedReceipt, User>(e => e.CreatedByUserId, "created_by_user_id");

        builder.HasIndex(e => e.ReceiptNumber).IsUnique().HasDatabaseName("ux_rcp_expected_receipt_receipt_number");
        builder.HasIndex(e => e.DocumentId).IsUnique().HasFilter("document_id IS NOT NULL").HasDatabaseName("ux_rcp_expected_receipt_document_id");
        builder.HasIndex(e => new { e.UnitId, e.StatusCode }).HasDatabaseName("ix_rcp_expected_receipt_unit_id_status_code");
    }
}

/// <summary><c>rcp_expected_receipt_line</c>.</summary>
internal sealed class ExpectedReceiptLineConfiguration : IEntityTypeConfiguration<ExpectedReceiptLine>
{
    public void Configure(EntityTypeBuilder<ExpectedReceiptLine> builder)
    {
        builder.ToTable("rcp_expected_receipt_line");
        builder.HasGuidPrimaryKey(e => e.Id);
        builder.Property(e => e.ReceiptId).HasTextColumn("receipt_id");
        builder.Property(e => e.LineNo).HasIntegerColumn("line_no");
        builder.Property(e => e.ItemTypeId).HasTextColumn("item_type_id");
        builder.Property(e => e.ExpectedQuantity).HasIntegerColumn("expected_quantity");
        builder.Property(e => e.ExpectedSerials).HasTextColumn("expected_serials");
        builder.Property(e => e.DocumentReference).HasTextColumn("document_reference");

        builder.HasCheck("line_no", "line_no > 0");
        builder.HasCheck("expected_quantity", "expected_quantity > 0");
        builder.HasRestrictedReference<ExpectedReceiptLine, ExpectedReceipt>(e => e.ReceiptId, "receipt_id");
        builder.HasRestrictedReference<ExpectedReceiptLine, ItemType>(e => e.ItemTypeId, "item_type_id");
        builder.HasIndex(e => new { e.ReceiptId, e.LineNo }).IsUnique().HasDatabaseName("ux_rcp_expected_receipt_line_receipt_id_line_no");
    }
}

/// <summary><c>rcp_board_setting</c>: the Receiving Board as ordered by the CO; history is kept.</summary>
internal sealed class BoardSettingConfiguration : IEntityTypeConfiguration<BoardSetting>
{
    public void Configure(EntityTypeBuilder<BoardSetting> builder)
    {
        builder.ToTable("rcp_board_setting");
        builder.HasGuidPrimaryKey(e => e.Id);
        builder.Property(e => e.UnitId).HasTextColumn("unit_id");
        builder.Property(e => e.OrderReference).HasTextColumn("order_reference");
        builder.Property(e => e.EffectiveFrom).HasTextColumn("effective_from");
        builder.Property(e => e.EffectiveTo).HasTextColumn("effective_to");
        builder.Property(e => e.CreatedByUserId).HasTextColumn("created_by_user_id");
        builder.Property(e => e.CreatedAt).HasUtcTimestampColumn("created_at");
        builder.HasRowVersion(e => e.RowVersion);

        builder.HasCheck("order_reference", "length(trim(order_reference)) > 0");
        builder.HasCheck("period", "effective_to IS NULL OR effective_to >= effective_from");
        builder.HasRestrictedReference<BoardSetting, Unit>(e => e.UnitId, "unit_id");
        builder.HasRestrictedReference<BoardSetting, User>(e => e.CreatedByUserId, "created_by_user_id");
        builder.HasIndex(e => new { e.UnitId, e.EffectiveFrom }).HasDatabaseName("ix_rcp_board_setting_unit_id_effective_from");
    }
}

/// <summary><c>rcp_board_setting_member</c>.</summary>
internal sealed class BoardSettingMemberConfiguration : IEntityTypeConfiguration<BoardSettingMember>
{
    public void Configure(EntityTypeBuilder<BoardSettingMember> builder)
    {
        builder.ToTable("rcp_board_setting_member");
        builder.HasGuidPrimaryKey(e => e.Id);
        builder.Property(e => e.SettingId).HasTextColumn("setting_id");
        builder.Property(e => e.RoleLabel).HasTextColumn("role_label");
        builder.Property(e => e.AppointmentId).HasTextColumn("appointment_id");
        builder.Property(e => e.PersonId).HasTextColumn("person_id");
        builder.HasBooleanColumn(e => e.IsMandatory, "is_mandatory", defaultValue: true);

        builder.HasCheck("role_label", "length(trim(role_label)) > 0");
        builder.HasCheck("who", "appointment_id IS NOT NULL OR person_id IS NOT NULL");
        builder.HasRestrictedReference<BoardSettingMember, BoardSetting>(e => e.SettingId, "setting_id");
        builder.HasRestrictedReference<BoardSettingMember, Appointment>(e => e.AppointmentId, "appointment_id");
        builder.HasRestrictedReference<BoardSettingMember, Person>(e => e.PersonId, "person_id");
        builder.HasIndex(e => e.SettingId).HasDatabaseName("ix_rcp_board_setting_member_setting_id");
    }
}

/// <summary><c>rcp_receipt_board_member</c>: the receipt's own copy of the board and each member's participation.</summary>
internal sealed class ReceiptBoardMemberConfiguration : IEntityTypeConfiguration<ReceiptBoardMember>
{
    public void Configure(EntityTypeBuilder<ReceiptBoardMember> builder)
    {
        builder.ToTable("rcp_receipt_board_member");
        builder.HasGuidPrimaryKey(e => e.Id);
        builder.Property(e => e.ReceiptId).HasTextColumn("receipt_id");
        builder.Property(e => e.RoleLabel).HasTextColumn("role_label");
        builder.Property(e => e.PersonId).HasTextColumn("person_id");
        builder.HasBooleanColumn(e => e.IsMandatory, "is_mandatory", defaultValue: true);
        builder.Property(e => e.ParticipatedByUserId).HasTextColumn("participated_by_user_id");
        builder.Property(e => e.ParticipatedAt).HasUtcTimestampColumn("participated_at");
        builder.Property(e => e.Remarks).HasTextColumn("remarks");

        builder.HasCheck("participated", "(participated_at IS NULL) = (participated_by_user_id IS NULL)");
        builder.HasRestrictedReference<ReceiptBoardMember, ExpectedReceipt>(e => e.ReceiptId, "receipt_id");
        builder.HasRestrictedReference<ReceiptBoardMember, Person>(e => e.PersonId, "person_id");
        builder.HasRestrictedReference<ReceiptBoardMember, User>(e => e.ParticipatedByUserId, "participated_by_user_id");
        builder.HasIndex(e => new { e.ReceiptId, e.PersonId, e.RoleLabel }).IsUnique().HasDatabaseName("ux_rcp_receipt_board_member_receipt_id_person_id_role_label");
    }
}

/// <summary><c>rcp_receipt_check</c>.</summary>
internal sealed class ReceiptCheckConfiguration : IEntityTypeConfiguration<ReceiptCheck>
{
    public void Configure(EntityTypeBuilder<ReceiptCheck> builder)
    {
        builder.ToTable("rcp_receipt_check");
        builder.HasGuidPrimaryKey(e => e.Id);
        builder.Property(e => e.ReceiptId).HasTextColumn("receipt_id");
        builder.Property(e => e.CheckCode).HasTextColumn("check_code");
        builder.Property(e => e.ResultCode).HasTextColumn("result_code");
        builder.Property(e => e.Remarks).HasTextColumn("remarks");
        builder.Property(e => e.CheckedByUserId).HasTextColumn("checked_by_user_id");
        builder.Property(e => e.CheckedAt).HasUtcTimestampColumn("checked_at");

        builder.HasCodeCheck("check_code", ReceiptCheckCodes.All);
        builder.HasCodeCheck("result_code", ReceiptCheckResults.All);
        builder.HasRestrictedReference<ReceiptCheck, ExpectedReceipt>(e => e.ReceiptId, "receipt_id");
        builder.HasRestrictedReference<ReceiptCheck, User>(e => e.CheckedByUserId, "checked_by_user_id");
        builder.HasIndex(e => new { e.ReceiptId, e.CheckCode }).IsUnique().HasDatabaseName("ux_rcp_receipt_check_receipt_id_check_code");
    }
}

/// <summary><c>rcp_receipt_discrepancy</c>: discrepancies raised when a receipt was accepted (one discrepancy belongs to one receipt).</summary>
internal sealed class ReceiptDiscrepancyConfiguration : IEntityTypeConfiguration<ReceiptDiscrepancy>
{
    public void Configure(EntityTypeBuilder<ReceiptDiscrepancy> builder)
    {
        builder.ToTable("rcp_receipt_discrepancy");
        builder.HasGuidPrimaryKey(e => e.Id);
        builder.Property(e => e.ReceiptId).HasTextColumn("receipt_id");
        builder.Property(e => e.DiscrepancyId).HasTextColumn("discrepancy_id");

        builder.HasRestrictedReference<ReceiptDiscrepancy, ExpectedReceipt>(e => e.ReceiptId, "receipt_id");
        builder.HasRestrictedReference<ReceiptDiscrepancy, Discrepancy>(e => e.DiscrepancyId, "discrepancy_id");
        builder.HasIndex(e => e.DiscrepancyId).IsUnique().HasDatabaseName("ux_rcp_receipt_discrepancy_discrepancy_id");
        builder.HasIndex(e => e.ReceiptId).HasDatabaseName("ix_rcp_receipt_discrepancy_receipt_id");
    }
}
