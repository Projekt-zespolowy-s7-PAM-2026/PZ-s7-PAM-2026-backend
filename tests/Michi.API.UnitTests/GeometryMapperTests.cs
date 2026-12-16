using Michi.API.Mappers;
using NetTopologySuite;
using NetTopologySuite.Geometries;

namespace Michi.API.UnitTests;

public sealed class GeometryMapperTests
{
    private static readonly GeometryFactory GeometryFactory =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    [Fact]
    public void ToGeoJson_Point_MapsAsLongitudeLatitude()
    {
        var point = GeometryFactory.CreatePoint(
            new Coordinate(16.16264164930966, 51.21191214526074)
        );

        var result = GeometryMapper.ToGeoJson(point);

        Assert.Equal("Point", result.Type);
        Assert.Equal([16.16264164930966, 51.21191214526074], result.Coordinates);
    }

    [Fact]
    public void ToGeoJson_LineString_MapsCoordinatesInOrder()
    {
        var line = GeometryFactory.CreateLineString([
            new Coordinate(16.16264164930966, 51.21191214526074),
            new Coordinate(16.1655, 51.2088),
            new Coordinate(16.168747286354538, 51.20569997819296),
        ]);

        var result = GeometryMapper.ToGeoJson(line);

        Assert.Equal("LineString", result.Type);
        Assert.Equal(3, result.Coordinates.Length);
        Assert.Equal([16.16264164930966, 51.21191214526074], result.Coordinates[0]);
        Assert.Equal([16.1655, 51.2088], result.Coordinates[1]);
        Assert.Equal([16.168747286354538, 51.20569997819296], result.Coordinates[2]);
    }

    [Fact]
    public void ToGeoJson_EmptyLineString_ReturnsEmptyCoordinates()
    {
        var emptyLine = LineString.Empty;

        var result = GeometryMapper.ToGeoJson(emptyLine);

        Assert.Equal("LineString", result.Type);
        Assert.Empty(result.Coordinates);
    }
}
