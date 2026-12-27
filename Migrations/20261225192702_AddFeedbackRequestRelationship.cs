using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Exovia.Migrations
{
    /// <inheritdoc />
    public partial class AddFeedbackRequestRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Feedbacks_LearningRequests_LearningRequestId",
                table: "Feedbacks");

            migrationBuilder.DropIndex(
                name: "IX_Feedbacks_LearningRequestId",
                table: "Feedbacks");

            migrationBuilder.CreateIndex(
                name: "IX_Feedbacks_LearningRequestId_ReviewerId",
                table: "Feedbacks",
                columns: new[] { "LearningRequestId", "ReviewerId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Feedbacks_LearningRequests_LearningRequestId",
                table: "Feedbacks",
                column: "LearningRequestId",
                principalTable: "LearningRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Feedbacks_LearningRequests_LearningRequestId",
                table: "Feedbacks");

            migrationBuilder.DropIndex(
                name: "IX_Feedbacks_LearningRequestId_ReviewerId",
                table: "Feedbacks");

            migrationBuilder.CreateIndex(
                name: "IX_Feedbacks_LearningRequestId",
                table: "Feedbacks",
                column: "LearningRequestId");

            migrationBuilder.AddForeignKey(
                name: "FK_Feedbacks_LearningRequests_LearningRequestId",
                table: "Feedbacks",
                column: "LearningRequestId",
                principalTable: "LearningRequests",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
