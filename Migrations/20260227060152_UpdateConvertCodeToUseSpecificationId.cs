using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaterialManagementApi.Migrations
{
    /// <inheritdoc />
    public partial class UpdateConvertCodeToUseSpecificationId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SourceCode",
                table: "ConvertCodes");

            migrationBuilder.AddColumn<int>(
                name: "SpecificationId",
                table: "ConvertCodes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_ConvertCodes_SpecificationId",
                table: "ConvertCodes",
                column: "SpecificationId");

            migrationBuilder.AddForeignKey(
                name: "FK_ConvertCodes_Specifications_SpecificationId",
                table: "ConvertCodes",
                column: "SpecificationId",
                principalTable: "Specifications",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ConvertCodes_Specifications_SpecificationId",
                table: "ConvertCodes");

            migrationBuilder.DropIndex(
                name: "IX_ConvertCodes_SpecificationId",
                table: "ConvertCodes");

            migrationBuilder.DropColumn(
                name: "SpecificationId",
                table: "ConvertCodes");

            migrationBuilder.AddColumn<string>(
                name: "SourceCode",
                table: "ConvertCodes",
                type: "longtext",
                nullable: false)
                .Annotation("MySql:CharSet", "utf8mb4");
        }
    }
}
