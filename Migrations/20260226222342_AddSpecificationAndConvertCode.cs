using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaterialManagementApi.Migrations
{
    /// <inheritdoc />
    public partial class AddSpecificationAndConvertCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConvertCodes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGeneratedOnAdd", true),
                    SourceCode = table.Column<string>(type: "longtext", nullable: false),
                    Prompt = table.Column<string>(type: "longtext", nullable: false),
                    AiMode = table.Column<string>(type: "longtext", nullable: false),
                    ConvertedCode = table.Column<string>(type: "longtext", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConvertCodes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Specifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGeneratedOnAdd", true),
                    Code = table.Column<string>(type: "longtext", nullable: false),
                    Description = table.Column<string>(type: "longtext", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Specifications", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConvertCodes");

            migrationBuilder.DropTable(
                name: "Specifications");
        }
    }
}
