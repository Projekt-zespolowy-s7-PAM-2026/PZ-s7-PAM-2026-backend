using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Railway.Stations.Data.Migrations;

[DbContext(typeof(RailwayDbContext))]
[Migration("20261213000000_CreateRailwayStations")]
public sealed class CreateRailwayStations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql(SqlScripts.Load("schema"));

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropTable("railway_stations");
}