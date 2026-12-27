using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Exovia.Migrations
{
    /// <inheritdoc />
    public partial class AddCompletionConfirmation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Messages_LearningRequests_LearningRequestId",
                table: "Messages");

            migrationBuilder.AddColumn<bool>(
                name: "ReceiverCompleted",
                table: "LearningRequests",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "SenderCompleted",
                table: "LearningRequests",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_LearningRequests_LearningRequestId",
                table: "Messages",
                column: "LearningRequestId",
                principalTable: "LearningRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Messages_LearningRequests_LearningRequestId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ReceiverCompleted",
                table: "LearningRequests");

            migrationBuilder.DropColumn(
                name: "SenderCompleted",
                table: "LearningRequests");

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_LearningRequests_LearningRequestId",
                table: "Messages",
                column: "LearningRequestId",
                principalTable: "LearningRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
