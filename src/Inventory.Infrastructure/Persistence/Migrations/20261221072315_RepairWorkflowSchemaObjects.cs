using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// W4 Phase 1 companion: creates the trigger set of the eight repair tables (literal copy of the matching
    /// <c>SchemaSql</c> triggers, so later <c>SchemaSql</c> edits cannot change migration history). Additive: every trigger is on a
    /// new table; no existing table is touched, rebuilt or given a trigger. <c>Down</c> drops only these triggers.
    /// </summary>
    public partial class RepairWorkflowSchemaObjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_flow_case_item_ins;");
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_mnt_repair_flow_case_item_ins BEFORE INSERT ON mnt_repair_flow
                FOR EACH ROW WHEN NEW.case_id IS NOT NULL AND (SELECT serialized_item_id FROM mnt_case WHERE id = NEW.case_id) IS NOT NEW.serialized_item_id
                BEGIN
                    SELECT RAISE(ABORT, 'mnt_repair_flow: case belongs to a different item');
                END;
                """);

            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_flow_case_item_upd;");
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_mnt_repair_flow_case_item_upd BEFORE UPDATE OF case_id, serialized_item_id ON mnt_repair_flow
                FOR EACH ROW WHEN NEW.case_id IS NOT NULL AND (SELECT serialized_item_id FROM mnt_case WHERE id = NEW.case_id) IS NOT NEW.serialized_item_id
                BEGIN
                    SELECT RAISE(ABORT, 'mnt_repair_flow: case belongs to a different item');
                END;
                """);

            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_flow_no_delete;");
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_mnt_repair_flow_no_delete BEFORE DELETE ON mnt_repair_flow
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'mnt_repair_flow: record cannot be deleted; deactivate or cancel it instead');
                END;
                """);

            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_demand_no_delete;");
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_mnt_repair_demand_no_delete BEFORE DELETE ON mnt_repair_demand
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'mnt_repair_demand: record cannot be deleted; deactivate or cancel it instead');
                END;
                """);

            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_dispatch_no_delete;");
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_mnt_repair_dispatch_no_delete BEFORE DELETE ON mnt_repair_dispatch
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'mnt_repair_dispatch: record cannot be deleted; deactivate or cancel it instead');
                END;
                """);

            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_review_no_delete;");
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_mnt_repair_review_no_delete BEFORE DELETE ON mnt_repair_review
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'mnt_repair_review: record cannot be deleted; deactivate or cancel it instead');
                END;
                """);

            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_stage_history_no_update;");
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_mnt_repair_stage_history_no_update BEFORE UPDATE ON mnt_repair_stage_history
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'mnt_repair_stage_history: append-only record cannot be changed or deleted');
                END;
                """);

            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_stage_history_no_delete;");
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_mnt_repair_stage_history_no_delete BEFORE DELETE ON mnt_repair_stage_history
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'mnt_repair_stage_history: append-only record cannot be changed or deleted');
                END;
                """);

            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_assessment_no_update;");
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_mnt_repair_assessment_no_update BEFORE UPDATE ON mnt_repair_assessment
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'mnt_repair_assessment: append-only record cannot be changed or deleted');
                END;
                """);

            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_assessment_no_delete;");
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_mnt_repair_assessment_no_delete BEFORE DELETE ON mnt_repair_assessment
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'mnt_repair_assessment: append-only record cannot be changed or deleted');
                END;
                """);

            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_acceptance_no_update;");
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_mnt_repair_acceptance_no_update BEFORE UPDATE ON mnt_repair_acceptance
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'mnt_repair_acceptance: append-only record cannot be changed or deleted');
                END;
                """);

            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_acceptance_no_delete;");
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_mnt_repair_acceptance_no_delete BEFORE DELETE ON mnt_repair_acceptance
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'mnt_repair_acceptance: append-only record cannot be changed or deleted');
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_acceptance_no_delete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_acceptance_no_update;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_assessment_no_delete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_assessment_no_update;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_stage_history_no_delete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_stage_history_no_update;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_review_no_delete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_dispatch_no_delete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_demand_no_delete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_flow_no_delete;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_flow_case_item_upd;");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_repair_flow_case_item_ins;");
        }
    }
}
