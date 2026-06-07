using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaterialManagementApi.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueConstraintToSchemaGherkins : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "convertedcodes_id",
                table: "SchemaGherkins",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "specification_id",
                table: "SchemaGherkins",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_SchemaGherkins_Id_specification_id_convertedcodes_id",
                table: "SchemaGherkins",
                columns: new[] { "Id", "specification_id", "convertedcodes_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SchemaGherkins_Id_specification_id_convertedcodes_id",
                table: "SchemaGherkins");

            migrationBuilder.DropColumn(
                name: "convertedcodes_id",
                table: "SchemaGherkins");

            migrationBuilder.DropColumn(
                name: "specification_id",
                table: "SchemaGherkins");
        }
    }
}
