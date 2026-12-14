using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gems.TechSupport.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLastReminderAtToIssue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastReminderAt",
                table: "Issues",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastReminderAt",
                table: "Issues");
        }
    }
}
