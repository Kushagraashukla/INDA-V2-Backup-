using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCategoryAssignmentModeObjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Companion of AddCategoryAssignmentMode: SQLite rebuilds inv_item_category there, which drops its no-delete trigger.
            // Literal copy of the SchemaSql trigger. Rolling back the pair drops the trigger with the rebuilt table (development only; a production rollback is a restore from backup).
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_inv_item_category_no_delete;");
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_inv_item_category_no_delete BEFORE DELETE ON inv_item_category
                FOR EACH ROW WHEN 1
                BEGIN
                    SELECT RAISE(ABORT, 'inv_item_category: record cannot be deleted; deactivate or cancel it instead');
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
