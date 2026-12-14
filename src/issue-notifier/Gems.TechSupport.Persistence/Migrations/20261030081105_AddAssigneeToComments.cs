using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gems.TechSupport.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAssigneeToComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Comments_Contacts_ContactId",
                table: "Comments");

            migrationBuilder.AlterColumn<long>(
                name: "ContactId",
                table: "Comments",
                type: "bigint",
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<long>(
                name: "AssigneeId",
                table: "Comments",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Comments_AssigneeId",
                table: "Comments",
                column: "AssigneeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Comments_Assignees_AssigneeId",
                table: "Comments",
                column: "AssigneeId",
                principalTable: "Assignees",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Comments_Contacts_ContactId",
                table: "Comments",
                column: "ContactId",
                principalTable: "Contacts",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Comments_Assignees_AssigneeId",
                table: "Comments");

            migrationBuilder.DropForeignKey(
                name: "FK_Comments_Contacts_ContactId",
                table: "Comments");

            migrationBuilder.DropIndex(
                name: "IX_Comments_AssigneeId",
                table: "Comments");

            migrationBuilder.DropColumn(
                name: "AssigneeId",
                table: "Comments");

            migrationBuilder.AlterColumn<long>(
                name: "ContactId",
                table: "Comments",
                type: "bigint",
                nullable: false,
                defaultValue: 0L,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Comments_Contacts_ContactId",
                table: "Comments",
                column: "ContactId",
                principalTable: "Contacts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
