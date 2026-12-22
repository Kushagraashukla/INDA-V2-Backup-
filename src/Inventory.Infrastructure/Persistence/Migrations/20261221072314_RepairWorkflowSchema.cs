using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RepairWorkflowSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "mnt_repair_flow",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    serialized_item_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    stage_code = table.Column<string>(type: "TEXT", nullable: false),
                    case_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    opened_at = table.Column<string>(type: "TEXT", nullable: false),
                    opened_by_user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    closed_at = table.Column<string>(type: "TEXT", nullable: true),
                    close_outcome_code = table.Column<string>(type: "TEXT", nullable: true),
                    row_version = table.Column<long>(type: "INTEGER", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mnt_repair_flow", x => x.id);
                    table.CheckConstraint("ck_mnt_repair_flow_closed_pair", "(closed_at IS NULL) = (close_outcome_code IS NULL)");
                    table.CheckConstraint("ck_mnt_repair_flow_id_length", "length(id) = 36");
                    table.CheckConstraint("ck_mnt_repair_flow_stage_code", "length(trim(stage_code)) > 0");
                    table.ForeignKey(
                        name: "fk_mnt_repair_flow_case_id",
                        column: x => x.case_id,
                        principalTable: "mnt_case",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_flow_opened_by_user_id",
                        column: x => x.opened_by_user_id,
                        principalTable: "idn_user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_flow_serialized_item_id",
                        column: x => x.serialized_item_id,
                        principalTable: "inv_serialized_item",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "mnt_repair_assessment",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    flow_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    assessment_no = table.Column<int>(type: "INTEGER", nullable: false),
                    classification_code = table.Column<string>(type: "TEXT", nullable: false),
                    findings = table.Column<string>(type: "TEXT", nullable: true),
                    assessed_by_user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    assessed_at = table.Column<string>(type: "TEXT", nullable: false),
                    inspection_id = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mnt_repair_assessment", x => x.id);
                    table.UniqueConstraint("ux_mnt_repair_assessment_id_flow_id", x => new { x.id, x.flow_id });
                    table.CheckConstraint("ck_mnt_repair_assessment_assessment_no", "assessment_no >= 1");
                    table.CheckConstraint("ck_mnt_repair_assessment_classification_code", "length(trim(classification_code)) > 0");
                    table.CheckConstraint("ck_mnt_repair_assessment_id_length", "length(id) = 36");
                    table.ForeignKey(
                        name: "fk_mnt_repair_assessment_assessed_by_user_id",
                        column: x => x.assessed_by_user_id,
                        principalTable: "idn_user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_assessment_flow_id",
                        column: x => x.flow_id,
                        principalTable: "mnt_repair_flow",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_assessment_inspection_id",
                        column: x => x.inspection_id,
                        principalTable: "mnt_inspection",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "mnt_repair_demand",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    flow_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    demand_number = table.Column<string>(type: "TEXT", nullable: false),
                    raised_by_user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    raised_at = table.Column<string>(type: "TEXT", nullable: false),
                    approval_request_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    status_code = table.Column<string>(type: "TEXT", nullable: false),
                    authority_reference = table.Column<string>(type: "TEXT", nullable: true),
                    cancelled_at = table.Column<string>(type: "TEXT", nullable: true),
                    row_version = table.Column<long>(type: "INTEGER", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mnt_repair_demand", x => x.id);
                    table.CheckConstraint("ck_mnt_repair_demand_id_length", "length(id) = 36");
                    table.CheckConstraint("ck_mnt_repair_demand_status_code", "length(trim(status_code)) > 0");
                    table.ForeignKey(
                        name: "fk_mnt_repair_demand_approval_request_id",
                        column: x => x.approval_request_id,
                        principalTable: "apr_request",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_demand_flow_id",
                        column: x => x.flow_id,
                        principalTable: "mnt_repair_flow",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_demand_raised_by_user_id",
                        column: x => x.raised_by_user_id,
                        principalTable: "idn_user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "mnt_repair_dispatch",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    flow_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    leg_code = table.Column<string>(type: "TEXT", nullable: false),
                    round_no = table.Column<int>(type: "INTEGER", nullable: false),
                    workshop_reference = table.Column<string>(type: "TEXT", nullable: true),
                    approval_request_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    status_code = table.Column<string>(type: "TEXT", nullable: false),
                    dispatch_document_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    receipt_document_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    row_version = table.Column<long>(type: "INTEGER", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mnt_repair_dispatch", x => x.id);
                    table.UniqueConstraint("ux_mnt_repair_dispatch_id_flow_id", x => new { x.id, x.flow_id });
                    table.CheckConstraint("ck_mnt_repair_dispatch_id_length", "length(id) = 36");
                    table.CheckConstraint("ck_mnt_repair_dispatch_leg_code", "leg_code IN ('OUTWARD','RETURN')");
                    table.CheckConstraint("ck_mnt_repair_dispatch_round_no", "round_no >= 1");
                    table.CheckConstraint("ck_mnt_repair_dispatch_status_code", "status_code IN ('AUTHORISED','CANCELLED')");
                    table.ForeignKey(
                        name: "fk_mnt_repair_dispatch_approval_request_id",
                        column: x => x.approval_request_id,
                        principalTable: "apr_request",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_dispatch_dispatch_document_id",
                        column: x => x.dispatch_document_id,
                        principalTable: "trx_document",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_dispatch_flow_id",
                        column: x => x.flow_id,
                        principalTable: "mnt_repair_flow",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_dispatch_receipt_document_id",
                        column: x => x.receipt_document_id,
                        principalTable: "trx_document",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "mnt_repair_flow_defect",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    flow_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    defect_id = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mnt_repair_flow_defect", x => x.id);
                    table.CheckConstraint("ck_mnt_repair_flow_defect_id_length", "length(id) = 36");
                    table.ForeignKey(
                        name: "fk_mnt_repair_flow_defect_defect_id",
                        column: x => x.defect_id,
                        principalTable: "mnt_defect",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_flow_defect_flow_id",
                        column: x => x.flow_id,
                        principalTable: "mnt_repair_flow",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "mnt_repair_stage_history",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    flow_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    seq = table.Column<int>(type: "INTEGER", nullable: false),
                    from_stage = table.Column<string>(type: "TEXT", nullable: true),
                    to_stage = table.Column<string>(type: "TEXT", nullable: false),
                    changed_at = table.Column<string>(type: "TEXT", nullable: false),
                    changed_by_user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    note = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mnt_repair_stage_history", x => x.id);
                    table.CheckConstraint("ck_mnt_repair_stage_history_id_length", "length(id) = 36");
                    table.CheckConstraint("ck_mnt_repair_stage_history_seq", "seq >= 1");
                    table.ForeignKey(
                        name: "fk_mnt_repair_stage_history_changed_by_user_id",
                        column: x => x.changed_by_user_id,
                        principalTable: "idn_user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_stage_history_flow_id",
                        column: x => x.flow_id,
                        principalTable: "mnt_repair_flow",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "mnt_repair_review",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    assessment_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    flow_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    reviewed_by_user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    reviewed_at = table.Column<string>(type: "TEXT", nullable: false),
                    remarks = table.Column<string>(type: "TEXT", nullable: true),
                    qm_informed_by_user_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    qm_informed_at = table.Column<string>(type: "TEXT", nullable: true),
                    row_version = table.Column<long>(type: "INTEGER", nullable: false, defaultValue: 1L)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mnt_repair_review", x => x.id);
                    table.CheckConstraint("ck_mnt_repair_review_id_length", "length(id) = 36");
                    table.CheckConstraint("ck_mnt_repair_review_qm_informed_pair", "(qm_informed_by_user_id IS NULL) = (qm_informed_at IS NULL)");
                    table.ForeignKey(
                        name: "fk_mnt_repair_review_assessment_id_flow_id",
                        columns: x => new { x.assessment_id, x.flow_id },
                        principalTable: "mnt_repair_assessment",
                        principalColumns: new[] { "id", "flow_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_review_flow_id",
                        column: x => x.flow_id,
                        principalTable: "mnt_repair_flow",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_review_qm_informed_by_user_id",
                        column: x => x.qm_informed_by_user_id,
                        principalTable: "idn_user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_review_reviewed_by_user_id",
                        column: x => x.reviewed_by_user_id,
                        principalTable: "idn_user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "mnt_repair_acceptance",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "TEXT", nullable: false),
                    flow_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    dispatch_id = table.Column<Guid>(type: "TEXT", nullable: true),
                    result_code = table.Column<string>(type: "TEXT", nullable: false),
                    findings = table.Column<string>(type: "TEXT", nullable: true),
                    accepted_by_user_id = table.Column<Guid>(type: "TEXT", nullable: false),
                    accepted_at = table.Column<string>(type: "TEXT", nullable: false),
                    inspection_id = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mnt_repair_acceptance", x => x.id);
                    table.CheckConstraint("ck_mnt_repair_acceptance_id_length", "length(id) = 36");
                    table.CheckConstraint("ck_mnt_repair_acceptance_result_code", "result_code IN ('ACCEPTED','NOT_ACCEPTED')");
                    table.ForeignKey(
                        name: "fk_mnt_repair_acceptance_accepted_by_user_id",
                        column: x => x.accepted_by_user_id,
                        principalTable: "idn_user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_acceptance_dispatch_id_flow_id",
                        columns: x => new { x.dispatch_id, x.flow_id },
                        principalTable: "mnt_repair_dispatch",
                        principalColumns: new[] { "id", "flow_id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_acceptance_flow_id",
                        column: x => x.flow_id,
                        principalTable: "mnt_repair_flow",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_mnt_repair_acceptance_inspection_id",
                        column: x => x.inspection_id,
                        principalTable: "mnt_inspection",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ux_mnt_repair_assessment_flow_id_assessment_no",
                table: "mnt_repair_assessment",
                columns: new[] { "flow_id", "assessment_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_mnt_repair_demand_demand_number",
                table: "mnt_repair_demand",
                column: "demand_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_mnt_repair_demand_flow_id_live",
                table: "mnt_repair_demand",
                column: "flow_id",
                unique: true,
                filter: "cancelled_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ux_mnt_repair_dispatch_dispatch_document_id",
                table: "mnt_repair_dispatch",
                column: "dispatch_document_id",
                unique: true,
                filter: "dispatch_document_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_mnt_repair_dispatch_flow_id_live_leg",
                table: "mnt_repair_dispatch",
                column: "flow_id",
                unique: true,
                filter: "status_code = 'AUTHORISED' AND receipt_document_id IS NULL");

            migrationBuilder.CreateIndex(
                name: "ux_mnt_repair_dispatch_flow_id_round_no_leg_code",
                table: "mnt_repair_dispatch",
                columns: new[] { "flow_id", "round_no", "leg_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_mnt_repair_dispatch_receipt_document_id",
                table: "mnt_repair_dispatch",
                column: "receipt_document_id",
                unique: true,
                filter: "receipt_document_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_mnt_repair_flow_serialized_item_id_open",
                table: "mnt_repair_flow",
                column: "serialized_item_id",
                unique: true,
                filter: "closed_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ux_mnt_repair_flow_defect_defect_id",
                table: "mnt_repair_flow_defect",
                column: "defect_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_mnt_repair_review_assessment_id",
                table: "mnt_repair_review",
                column: "assessment_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_mnt_repair_stage_history_flow_id_seq",
                table: "mnt_repair_stage_history",
                columns: new[] { "flow_id", "seq" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "mnt_repair_acceptance");

            migrationBuilder.DropTable(
                name: "mnt_repair_demand");

            migrationBuilder.DropTable(
                name: "mnt_repair_flow_defect");

            migrationBuilder.DropTable(
                name: "mnt_repair_review");

            migrationBuilder.DropTable(
                name: "mnt_repair_stage_history");

            migrationBuilder.DropTable(
                name: "mnt_repair_dispatch");

            migrationBuilder.DropTable(
                name: "mnt_repair_assessment");

            migrationBuilder.DropTable(
                name: "mnt_repair_flow");
        }
    }
}
