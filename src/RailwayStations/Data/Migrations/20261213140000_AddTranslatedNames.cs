using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Railway.Stations.Data.Migrations;

[DbContext(typeof(RailwayDbContext))]
[Migration("20261213140000_AddTranslatedNames")]
public sealed class AddTranslatedNames : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql(SqlScripts.Load("add_names"));

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn("NameEn", "railway_stations");
        migrationBuilder.DropColumn("NamePl", "railway_stations");
    }
}