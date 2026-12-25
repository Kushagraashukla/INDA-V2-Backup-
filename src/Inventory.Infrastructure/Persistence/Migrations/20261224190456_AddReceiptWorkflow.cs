using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    /// <summary>
    /// Workflow 5 (receipt of new arms and equipment), steps 1-2: six new tables and their no-delete triggers (literal copies of the
    /// <c>SchemaSql</c> triggers). No existing table, column or index is touched. <c>Down</c> drops the six tables (their triggers go with them).
    /// </summary>
    public partial class AddReceiptWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "rcp_board_setting",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    unit_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    order_reference = table.Column<string>(type: "TEXT", nullable: false),
                    effective_from = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    effective_to = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    created_by_user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    created_at = table.Column<string>(type: "TEXT", nullable: false),
                    row_version = table.Column<long>(type: "INTEGER", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rcp_board_setting", x => x.id);
                    table.CheckConstraint("ck_rcp_board_setting_id_length", "length(id) = 36");
                    table.CheckConstraint("ck_rcp_board_setting_order_reference", "length(trim(order_reference)) > 0");
                    table.CheckConstraint("ck_rcp_board_setting_period", "effective_to IS NULL OR effective_to >= effective_from");
                    table.ForeignKey(
                        name: "fk_rcp_board_setting_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "idn_user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rcp_board_setting_unit_id",
                        column: x => x.unit_id,
                        principalTable: "org_unit",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rcp_board_setting_member",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    setting_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    role_label = table.Column<string>(type: "TEXT", nullable: false),
                    appointment_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    person_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    is_mandatory = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rcp_board_setting_member", x => x.id);
                    table.CheckConstraint("ck_rcp_board_setting_member_id_length", "length(id) = 36");
                    table.CheckConstraint("ck_rcp_board_setting_member_is_mandatory", "is_mandatory IN (0,1)");
                    table.CheckConstraint("ck_rcp_board_setting_member_role_label", "length(trim(role_label)) > 0");
                    table.CheckConstraint("ck_rcp_board_setting_member_who", "appointment_id IS NOT NULL OR person_id IS NOT NULL");
                    table.ForeignKey(
                        name: "fk_rcp_board_setting_member_appointment_id",
                        column: x => x.appointment_id,
                        principalTable: "org_appointment",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rcp_board_setting_member_person_id",
                        column: x => x.person_id,
                        principalTable: "per_person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rcp_board_setting_member_setting_id",
                        column: x => x.setting_id,
                        principalTable: "rcp_board_setting",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rcp_expected_receipt",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    receipt_number = table.Column<string>(type: "TEXT", nullable: false),
                    unit_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    store_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    receipt_type_code = table.Column<string>(type: "TEXT", nullable: false),
                    expected_on = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    consignor_unit_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    consignor_name = table.Column<string>(type: "TEXT", nullable: true),
                    authority_reference = table.Column<string>(type: "TEXT", nullable: false),
                    authority_date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    status_code = table.Column<string>(type: "TEXT", nullable: false, defaultValue: "EXPECTED"),
                    board_setting_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    certified_by_user_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    certified_at = table.Column<string>(type: "TEXT", nullable: true),
                    document_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    cancel_reason = table.Column<string>(type: "TEXT", nullable: true),
                    remarks = table.Column<string>(type: "TEXT", nullable: true),
                    created_by_user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    created_at = table.Column<string>(type: "TEXT", nullable: false),
                    updated_at = table.Column<string>(type: "TEXT", nullable: false),
                    row_version = table.Column<long>(type: "INTEGER", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rcp_expected_receipt", x => x.id);
                    table.CheckConstraint("ck_rcp_expected_receipt_authority_reference", "length(trim(authority_reference)) > 0");
                    table.CheckConstraint("ck_rcp_expected_receipt_certified", "status_code IN ('EXPECTED','CANCELLED') OR (certified_at IS NOT NULL AND certified_by_user_id IS NOT NULL)");
                    table.CheckConstraint("ck_rcp_expected_receipt_consignor", "consignor_unit_id IS NOT NULL OR (consignor_name IS NOT NULL AND length(trim(consignor_name)) > 0)");
                    table.CheckConstraint("ck_rcp_expected_receipt_id_length", "length(id) = 36");
                    table.CheckConstraint("ck_rcp_expected_receipt_receipt_type_code", "receipt_type_code IN ('SUPPLY_ORDER','TRANSFER','WORKSHOP_RETURN')");
                    table.CheckConstraint("ck_rcp_expected_receipt_status_code", "status_code IN ('EXPECTED','CERTIFIED','DRAFTED','CANCELLED')");
                    table.ForeignKey(
                        name: "fk_rcp_expected_receipt_board_setting_id",
                        column: x => x.board_setting_id,
                        principalTable: "rcp_board_setting",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rcp_expected_receipt_certified_by_user_id",
                        column: x => x.certified_by_user_id,
                        principalTable: "idn_user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rcp_expected_receipt_consignor_unit_id",
                        column: x => x.consignor_unit_id,
                        principalTable: "org_unit",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rcp_expected_receipt_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "idn_user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rcp_expected_receipt_document_id",
                        column: x => x.document_id,
                        principalTable: "trx_document",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rcp_expected_receipt_store_id",
                        column: x => x.store_id,
                        principalTable: "org_store",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rcp_expected_receipt_unit_id",
                        column: x => x.unit_id,
                        principalTable: "org_unit",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rcp_expected_receipt_line",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    receipt_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    line_no = table.Column<int>(type: "INTEGER", nullable: false),
                    item_type_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    expected_quantity = table.Column<int>(type: "INTEGER", nullable: false),
                    expected_serials = table.Column<string>(type: "TEXT", nullable: true),
                    document_reference = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rcp_expected_receipt_line", x => x.id);
                    table.CheckConstraint("ck_rcp_expected_receipt_line_expected_quantity", "expected_quantity > 0");
                    table.CheckConstraint("ck_rcp_expected_receipt_line_id_length", "length(id) = 36");
                    table.CheckConstraint("ck_rcp_expected_receipt_line_line_no", "line_no > 0");
                    table.ForeignKey(
                        name: "fk_rcp_expected_receipt_line_item_type_id",
                        column: x => x.item_type_id,
                        principalTable: "inv_item_type",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rcp_expected_receipt_line_receipt_id",
                        column: x => x.receipt_id,
                        principalTable: "rcp_expected_receipt",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rcp_receipt_board_member",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    receipt_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    role_label = table.Column<string>(type: "TEXT", nullable: false),
                    person_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    is_mandatory = table.Column<bool>(type: "INTEGER", nullable: false, defaultValue: true),
                    participated_by_user_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    participated_at = table.Column<string>(type: "TEXT", nullable: true),
                    remarks = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rcp_receipt_board_member", x => x.id);
                    table.CheckConstraint("ck_rcp_receipt_board_member_id_length", "length(id) = 36");
                    table.CheckConstraint("ck_rcp_receipt_board_member_is_mandatory", "is_mandatory IN (0,1)");
                    table.CheckConstraint("ck_rcp_receipt_board_member_participated", "(participated_at IS NULL) = (participated_by_user_id IS NULL)");
                    table.ForeignKey(
                        name: "fk_rcp_receipt_board_member_participated_by_user_id",
                        column: x => x.participated_by_user_id,
                        principalTable: "idn_user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rcp_receipt_board_member_person_id",
                        column: x => x.person_id,
                        principalTable: "per_person",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rcp_receipt_board_member_receipt_id",
                        column: x => x.receipt_id,
                        principalTable: "rcp_expected_receipt",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rcp_receipt_check",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    receipt_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    check_code = table.Column<string>(type: "TEXT", nullable: false),
                    result_code = table.Column<string>(type: "TEXT", nullable: false),
                    remarks = table.Column<string>(type: "TEXT", nullable: true),
                    checked_by_user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    checked_at = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rcp_receipt_check", x => x.id);
                    table.CheckConstraint("ck_rcp_receipt_check_check_code", "check_code IN ('DOCUMENTS','CONSIGNOR_AUTHORITY','PHYSICAL_ITEMS')");
                    table.CheckConstraint("ck_rcp_receipt_check_id_length", "length(id) = 36");
                    table.CheckConstraint("ck_rcp_receipt_check_result_code", "result_code IN ('PASS','FAIL','NOT_APPLICABLE')");
                    table.ForeignKey(
                        name: "fk_rcp_receipt_check_checked_by_user_id",
                        column: x => x.checked_by_user_id,
                        principalTable: "idn_user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rcp_receipt_check_receipt_id",
                        column: x => x.receipt_id,
                        principalTable: "rcp_expected_receipt",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_rcp_board_setting_unit_id_effective_from",
                table: "rcp_board_setting",
                columns: new[] { "unit_id", "effective_from" });

            migrationBuilder.CreateIndex(
                name: "ix_rcp_board_setting_member_setting_id",
                table: "rcp_board_setting_member",
                column: "setting_id");

            migrationBuilder.CreateIndex(
                name: "ix_rcp_expected_receipt_unit_id_status_code",
                table: "rcp_expected_receipt",
                columns: new[] { "unit_id", "status_code" });

            migrationBuilder.CreateIndex(
                name: "ux_rcp_expected_receipt_document_id",
                table: "rcp_expected_receipt",
                column: "document_id",
                unique: true,
                filter: "document_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_rcp_expected_receipt_receipt_number",
                table: "rcp_expected_receipt",
                column: "receipt_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_rcp_expected_receipt_line_receipt_id_line_no",
                table: "rcp_expected_receipt_line",
                columns: new[] { "receipt_id", "line_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_rcp_receipt_board_member_receipt_id_person_id_role_label",
                table: "rcp_receipt_board_member",
                columns: new[] { "receipt_id", "person_id", "role_label" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_rcp_receipt_check_receipt_id_check_code",
                table: "rcp_receipt_check",
                columns: new[] { "receipt_id", "check_code" },
                unique: true);
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_rcp_expected_receipt_no_delete BEFORE DELETE ON rcp_expected_receipt
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'rcp_expected_receipt: record cannot be deleted; deactivate or cancel it instead');
                END;
                """);
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_rcp_expected_receipt_line_no_delete BEFORE DELETE ON rcp_expected_receipt_line
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'rcp_expected_receipt_line: record cannot be deleted; deactivate or cancel it instead');
                END;
                """);
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_rcp_board_setting_no_delete BEFORE DELETE ON rcp_board_setting
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'rcp_board_setting: record cannot be deleted; deactivate or cancel it instead');
                END;
                """);
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_rcp_board_setting_member_no_delete BEFORE DELETE ON rcp_board_setting_member
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'rcp_board_setting_member: record cannot be deleted; deactivate or cancel it instead');
                END;
                """);
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_rcp_receipt_board_member_no_delete BEFORE DELETE ON rcp_receipt_board_member
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'rcp_receipt_board_member: record cannot be deleted; deactivate or cancel it instead');
                END;
                """);
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_rcp_receipt_check_no_delete BEFORE DELETE ON rcp_receipt_check
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'rcp_receipt_check: record cannot be deleted; deactivate or cancel it instead');
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "rcp_board_setting_member");

            migrationBuilder.DropTable(
                name: "rcp_expected_receipt_line");

            migrationBuilder.DropTable(
                name: "rcp_receipt_board_member");

            migrationBuilder.DropTable(
                name: "rcp_receipt_check");

            migrationBuilder.DropTable(
                name: "rcp_expected_receipt");

            migrationBuilder.DropTable(
                name: "rcp_board_setting");
        }
    }
}
