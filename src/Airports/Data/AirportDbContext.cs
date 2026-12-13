using Airports.Domain;
using Microsoft.EntityFrameworkCore;

namespace Airports.Data;

public sealed class AirportDbContext(
    DbContextOptions<AirportDbContext> options)
    : DbContext(options)
{
    public DbSet<Airport> Airports => Set<Airport>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("postgis");

        var airport = modelBuilder.Entity<Airport>();

        airport.ToTable("airports", table =>
{
    table.HasCheckConstraint(
        "ck_airports_iata_code",
        "\"IataCode\" ~ '^[A-Z]{3}$'");

    table.HasCheckConstraint(
        "ck_airports_icao_code",
        "\"IcaoCode\" IS NULL OR \"IcaoCode\" ~ '^[A-Z]{4}$'");

    table.HasCheckConstraint(
        "ck_airports_source_id",
        "\"OurAirportsId\" > 0");
});

        airport.HasKey(x => x.Id);

        airport.Property(x => x.Id)
            .ValueGeneratedNever();

        airport.Property(x => x.OurAirportsId)
            .IsRequired();

        airport.Property(x => x.Name)
            .IsRequired();

        airport.Property(x => x.IataCode)
            .HasMaxLength(3)
            .IsRequired();

        airport.Property(x => x.IcaoCode)
            .HasMaxLength(4);

        airport.Property(x => x.City)
            .IsRequired();

        airport.Property(x => x.Country)
            .IsRequired();

        airport.Property(x => x.Location)
            .HasColumnType("geography(Point,4326)")
            .IsRequired();

        airport.HasIndex(x => x.OurAirportsId)
            .IsUnique()
            .HasMethod("btree")
            .HasDatabaseName("ux_airports_source_id");

        airport.HasIndex(x => x.IataCode)
            .IsUnique()
            .HasMethod("btree")
            .HasDatabaseName("ux_airports_iata_code");

        airport.HasIndex(x => x.IcaoCode)
            .HasMethod("btree")
            .HasDatabaseName("ix_airports_icao_code");

        airport.HasIndex(x => x.City)
            .HasMethod("btree")
            .HasDatabaseName("ix_airports_city");

        airport.HasIndex(x => x.Location)
            .HasMethod("gist")
            .HasDatabaseName("ix_airports_location");
    }

    public static DbContextOptions<AirportDbContext> Options(
        string connectionString)
    {
        return new DbContextOptionsBuilder<AirportDbContext>()
            .UseNpgsql(connectionString, options =>
            {
                options.UseNetTopologySuite();

                options.MigrationsHistoryTable(
                    "__AirportsMigrationsHistory");
            })
            .Options;
    }
}