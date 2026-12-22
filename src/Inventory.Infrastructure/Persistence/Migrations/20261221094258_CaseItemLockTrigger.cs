using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// W4 Phase 2 (C-1): trigger-only migration. Creates <c>trg_mnt_case_item_locked</c> on <c>mnt_case</c> (literal copy of the matching
    /// <c>SchemaSql</c> trigger). No table, column or index changes and no rebuild. <c>Down</c> drops only this trigger.
    /// </summary>
    public partial class CaseItemLockTrigger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_case_item_locked;");
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_mnt_case_item_locked BEFORE UPDATE OF serialized_item_id ON mnt_case
                FOR EACH ROW WHEN NEW.serialized_item_id IS NOT OLD.serialized_item_id AND EXISTS (SELECT 1 FROM mnt_repair_flow WHERE case_id = OLD.id)
                BEGIN
                    SELECT RAISE(ABORT, 'mnt_case: item cannot change while a repair flow references the case');
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_mnt_case_item_locked;");
        }
    }
}
