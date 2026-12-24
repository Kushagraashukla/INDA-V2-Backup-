using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCategoryAssignmentMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "assignment_mode_code",
                table: "inv_item_category",
                type: "TEXT",
                nullable: false,
                defaultValue: "EITHER");

            migrationBuilder.AddCheckConstraint(
                name: "ck_inv_item_category_assignment_mode_code",
                table: "inv_item_category",
                sql: "assignment_mode_code IN ('INDIVIDUAL','TEAM','EITHER')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_inv_item_category_assignment_mode_code",
                table: "inv_item_category");

            migrationBuilder.DropColumn(
                name: "assignment_mode_code",
                table: "inv_item_category");
        }
    }
}
