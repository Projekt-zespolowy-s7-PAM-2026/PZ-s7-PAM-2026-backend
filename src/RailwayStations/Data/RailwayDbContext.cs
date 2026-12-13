using Microsoft.EntityFrameworkCore;
using Railway.Stations.Domain;

namespace Railway.Stations.Data;

public sealed class RailwayDbContext(DbContextOptions<RailwayDbContext> options) : DbContext(options)
{
    public DbSet<RailwayStation> Stations => Set<RailwayStation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("postgis");
        modelBuilder.HasPostgresExtension("pg_trgm");

        var station = modelBuilder.Entity<RailwayStation>();
        station.ToTable("railway_stations");
        station.HasKey(s => s.Id);
        station.Property(s => s.Name).IsRequired();
        station.HasIndex(s => s.NameEn).HasMethod("gin").HasOperators("gin_trgm_ops").HasDatabaseName("ix_railway_stations_name_en_trgm");
        station.HasIndex(s => s.NamePl).HasMethod("gin").HasOperators("gin_trgm_ops").HasDatabaseName("ix_railway_stations_name_pl_trgm");
        station.Property(s => s.CountryCode).HasColumnType("character(2)");
        station.Property(s => s.Location).HasColumnType("geography (point, 4326)");
        station.HasIndex(s => new { s.OsmType, s.OsmId }).IsUnique().HasDatabaseName("ux_railway_stations_osm");
        station.HasIndex(s => s.Location).HasMethod("gist").HasDatabaseName("ix_railway_stations_location");
        station.HasIndex(s => s.Name).HasMethod("gin").HasOperators("gin_trgm_ops")
            .HasDatabaseName("ix_railway_stations_name_trgm");
    }

    public static DbContextOptions<RailwayDbContext> Options(string connectionString) =>
        new DbContextOptionsBuilder<RailwayDbContext>()
            .UseNpgsql(connectionString, npgsql => npgsql.UseNetTopologySuite())
            .Options;
}