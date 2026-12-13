using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Airports.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAirportSourceIdAndRequireIata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "IataCode",
                table: "airports",
                type: "character varying(3)",
                maxLength: 3,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3,
                oldNullable: true);

            migrationBuilder.AddColumn<long>(
                name: "OurAirportsId",
                table: "airports",
                type: "bigint",
                nullable: false);

            migrationBuilder.CreateIndex(
                name: "ux_airports_source_id",
                table: "airports",
                column: "OurAirportsId",
                unique: true)
                .Annotation("Npgsql:IndexMethod", "btree");

            migrationBuilder.AddCheckConstraint(
                name: "ck_airports_iata_code",
                table: "airports",
                sql: "\"IataCode\" ~ '^[A-Z]{3}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_airports_icao_code",
                table: "airports",
                sql: "\"IcaoCode\" IS NULL OR \"IcaoCode\" ~ '^[A-Z]{4}$'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_airports_source_id",
                table: "airports",
                sql: "\"OurAirportsId\" > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_airports_iata_code",
                table: "airports");

            migrationBuilder.DropCheckConstraint(
                name: "ck_airports_icao_code",
                table: "airports");

            migrationBuilder.DropCheckConstraint(
                name: "ck_airports_source_id",
                table: "airports");

            migrationBuilder.DropIndex(
                name: "ux_airports_source_id",
                table: "airports");

            migrationBuilder.DropColumn(
                name: "OurAirportsId",
                table: "airports");

            migrationBuilder.AlterColumn<string>(
                name: "IataCode",
                table: "airports",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(3)",
                oldMaxLength: 3);
        }
    }
}