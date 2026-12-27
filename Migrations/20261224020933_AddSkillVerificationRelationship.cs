using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Exovia.Migrations
{
    /// <inheritdoc />
    public partial class AddSkillVerificationRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SkillId",
                table: "Verifications",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Verifications_SkillId",
                table: "Verifications",
                column: "SkillId",
                unique: true,
                filter: "[SkillId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Verifications_Skills_SkillId",
                table: "Verifications",
                column: "SkillId",
                principalTable: "Skills",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Verifications_Skills_SkillId",
                table: "Verifications");

            migrationBuilder.DropIndex(
                name: "IX_Verifications_SkillId",
                table: "Verifications");

            migrationBuilder.DropColumn(
                name: "SkillId",
                table: "Verifications");
        }
    }
}
