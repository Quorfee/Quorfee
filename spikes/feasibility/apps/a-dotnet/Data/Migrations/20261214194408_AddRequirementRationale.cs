using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QfSpike.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddRequirementRationale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Rationale",
                table: "Requirements",
                type: "TEXT",
                maxLength: 1000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Rationale",
                table: "Requirements");
        }
    }
}
