using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TuneShop.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddDrivetrain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Drivetrain",
                table: "Vehicles",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Rwd");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Drivetrain",
                table: "Vehicles");
        }
    }
}
