using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaterialManagementApi.Migrations
{
    /// <inheritdoc />
    public partial class codeType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CodeType",
                table: "ConvertCodes",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CodeType",
                table: "ConvertCodes");
        }
    }
}
