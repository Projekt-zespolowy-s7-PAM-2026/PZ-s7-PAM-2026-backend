using NetTopologySuite.Geometries;
using Railway.Stations.Domain;
using Xunit;

namespace RailwayStations.Tests;

public class RailwayStationTests
{
    [Fact]
    public void RailwayStation_NewInstance_HasGeneratedId()
    {
        var station = CreateStation();

        Assert.NotEqual(Guid.Empty, station.Id);
    }

    [Fact]
    public void RailwayStation_TwoInstances_HaveDifferentIds()
    {
        var first = CreateStation();
        var second = CreateStation();

        Assert.NotEqual(first.Id, second.Id);
    }

    private static RailwayStation CreateStation()
    {
        return new RailwayStation
        {
            OsmId = 123,
            OsmType = OsmElementType.Node,
            Name = "Station",
            CountryCode = "PL",
            Location = new Point(21, 52) { SRID = 4326 }
        };
    }
}
