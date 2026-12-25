using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReceiptAcceptance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "accepted_at",
                table: "rcp_expected_receipt",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "accepted_by_user_id",
                table: "rcp_expected_receipt",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "custody_at",
                table: "rcp_expected_receipt",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "custody_by_user_id",
                table: "rcp_expected_receipt",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "custody_person_id",
                table: "rcp_expected_receipt",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "rcp_receipt_discrepancy",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    receipt_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    discrepancy_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rcp_receipt_discrepancy", x => x.id);
                    table.CheckConstraint("ck_rcp_receipt_discrepancy_id_length", "length(id) = 36");
                    table.ForeignKey(
                        name: "fk_rcp_receipt_discrepancy_discrepancy_id",
                        column: x => x.discrepancy_id,
                        principalTable: "rec_discrepancy",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_rcp_receipt_discrepancy_receipt_id",
                        column: x => x.receipt_id,
                        principalTable: "rcp_expected_receipt",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_rcp_receipt_discrepancy_receipt_id",
                table: "rcp_receipt_discrepancy",
                column: "receipt_id");

            migrationBuilder.CreateIndex(
                name: "ux_rcp_receipt_discrepancy_discrepancy_id",
                table: "rcp_receipt_discrepancy",
                column: "discrepancy_id",
                unique: true);
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_rcp_receipt_discrepancy_no_delete BEFORE DELETE ON rcp_receipt_discrepancy
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'rcp_receipt_discrepancy: record cannot be deleted; deactivate or cancel it instead');
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "rcp_receipt_discrepancy");

            // Native DROP COLUMN (no table rebuild): a rebuild would drop the triggers of rcp_expected_receipt.
            migrationBuilder.Sql("ALTER TABLE rcp_expected_receipt DROP COLUMN accepted_at;");
            migrationBuilder.Sql("ALTER TABLE rcp_expected_receipt DROP COLUMN accepted_by_user_id;");
            migrationBuilder.Sql("ALTER TABLE rcp_expected_receipt DROP COLUMN custody_at;");
            migrationBuilder.Sql("ALTER TABLE rcp_expected_receipt DROP COLUMN custody_by_user_id;");
            migrationBuilder.Sql("ALTER TABLE rcp_expected_receipt DROP COLUMN custody_person_id;");
        }
    }
}
