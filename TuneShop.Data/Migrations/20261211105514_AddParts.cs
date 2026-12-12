using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TuneShop.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddParts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Parts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Weight = table.Column<double>(type: "double precision", nullable: false),
                    LaborHours = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    PartType = table.Column<string>(type: "character varying(21)", maxLength: 21, nullable: false),
                    BodyKitType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    DiscDiameterMm = table.Column<int>(type: "integer", nullable: true),
                    PadThickness = table.Column<int>(type: "integer", nullable: true),
                    RotorThickness = table.Column<int>(type: "integer", nullable: true),
                    BrakeType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Stage = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Cylinders = table.Column<int>(type: "integer", nullable: true),
                    DisplacementCc = table.Column<int>(type: "integer", nullable: true),
                    Horsepower = table.Column<int>(type: "integer", nullable: true),
                    Torque = table.Column<int>(type: "integer", nullable: true),
                    MaxRpm = table.Column<int>(type: "integer", nullable: true),
                    FuelType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ExhaustType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    IntakeType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    TemperatureDropC = table.Column<double>(type: "double precision", nullable: true),
                    Color = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Finish = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    SpoilerType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    SuspensionType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    DropMm = table.Column<int>(type: "integer", nullable: true),
                    Width = table.Column<int>(type: "integer", nullable: true),
                    AspectRatio = table.Column<int>(type: "integer", nullable: true),
                    TireDiameterInch = table.Column<int>(type: "integer", nullable: true),
                    TireType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    TransmissionType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    GearCount = table.Column<int>(type: "integer", nullable: true),
                    BoostBar = table.Column<double>(type: "double precision", nullable: true),
                    Level = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    Material = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    WheelDiameterInch = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Parts", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Parts");
        }
    }
}
