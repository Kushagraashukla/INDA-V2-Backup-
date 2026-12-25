using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Individual weapon identification: additive nullable columns, three unique (filtered) indexes and the trigger that makes an
    /// Asset ID permanent (literal copy of the matching <c>SchemaSql</c> trigger). Nothing existing changes and no table is rebuilt.
    /// <c>Down</c> removes only these objects.
    /// </summary>
    public partial class AddWeaponAssetIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "asset_id",
                table: "inv_serialized_item",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "chc_number",
                table: "inv_serialized_item",
                type: "TEXT",
                nullable: true,
                collation: "NOCASE");

            migrationBuilder.AddColumn<string>(
                name: "manufacturer_serial",
                table: "inv_serialized_item",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "asset_prefix",
                table: "inv_item_type",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "calibre",
                table: "inv_item_type",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "description",
                table: "inv_item_type",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "manufacturer",
                table: "inv_item_type",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_inv_serialized_item_asset_id",
                table: "inv_serialized_item",
                column: "asset_id",
                unique: true,
                filter: "asset_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_inv_serialized_item_item_type_id_chc_number",
                table: "inv_serialized_item",
                columns: new[] { "item_type_id", "chc_number" },
                unique: true,
                filter: "chc_number IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_inv_item_type_asset_prefix",
                table: "inv_item_type",
                column: "asset_prefix",
                unique: true,
                filter: "asset_prefix IS NOT NULL");

            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_inv_serialized_item_asset_id_immutable;");
            migrationBuilder.Sql("""
                CREATE TRIGGER trg_inv_serialized_item_asset_id_immutable BEFORE UPDATE OF asset_id ON inv_serialized_item
                FOR EACH ROW WHEN OLD.asset_id IS NOT NULL AND NEW.asset_id IS NOT OLD.asset_id
                BEGIN
                    SELECT RAISE(ABORT, 'inv_serialized_item: the Asset ID is permanent and cannot be changed');
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_inv_serialized_item_asset_id_immutable;");

            migrationBuilder.DropIndex(
                name: "ux_inv_serialized_item_asset_id",
                table: "inv_serialized_item");

            migrationBuilder.DropIndex(
                name: "ux_inv_serialized_item_item_type_id_chc_number",
                table: "inv_serialized_item");

            migrationBuilder.DropIndex(
                name: "ux_inv_item_type_asset_prefix",
                table: "inv_item_type");

            // Native DROP COLUMN (no table rebuild): a rebuild would break the triggers that reference these tables.
            migrationBuilder.Sql("ALTER TABLE inv_serialized_item DROP COLUMN asset_id;");
            migrationBuilder.Sql("ALTER TABLE inv_serialized_item DROP COLUMN chc_number;");
            migrationBuilder.Sql("ALTER TABLE inv_serialized_item DROP COLUMN manufacturer_serial;");
            migrationBuilder.Sql("ALTER TABLE inv_item_type DROP COLUMN asset_prefix;");
            migrationBuilder.Sql("ALTER TABLE inv_item_type DROP COLUMN calibre;");
            migrationBuilder.Sql("ALTER TABLE inv_item_type DROP COLUMN description;");
            migrationBuilder.Sql("ALTER TABLE inv_item_type DROP COLUMN manufacturer;");
        }
    }
}
