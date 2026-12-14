using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gems.TechSupport.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDeletedToIssue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Deleted",
                table: "Issues",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Deleted",
                table: "Issues");
        }
    }
}
