using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TuneShop.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStockParts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "StockForVehicleId",
                table: "Parts",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Parts_StockForVehicleId",
                table: "Parts",
                column: "StockForVehicleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Parts_Vehicles_StockForVehicleId",
                table: "Parts",
                column: "StockForVehicleId",
                principalTable: "Vehicles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Parts_Vehicles_StockForVehicleId",
                table: "Parts");

            migrationBuilder.DropIndex(
                name: "IX_Parts_StockForVehicleId",
                table: "Parts");

            migrationBuilder.DropColumn(
                name: "StockForVehicleId",
                table: "Parts");
        }
    }
}
