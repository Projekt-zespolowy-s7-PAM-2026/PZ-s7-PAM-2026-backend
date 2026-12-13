using Airports.Domain;
using NetTopologySuite.Geometries;

namespace Airports.Tests;

public sealed class AirportTests
{
    [Fact]
    public void Airport_ShouldContainCorrectSpatialCoordinates()
    {
        var airport = new Airport
        {
            OurAirportsId = 2637,
            Name = "Warsaw Chopin Airport",
            IataCode = "WAW",
            IcaoCode = "EPWA",
            City = "Warsaw",
            Country = "PL",
            Location = new Point(20.9671, 52.165699)
            {
                SRID = 4326
            }
        };

        Assert.NotEqual(Guid.Empty, airport.Id);
        Assert.Equal(2637L, airport.OurAirportsId);
        Assert.Equal("WAW", airport.IataCode);
        Assert.Equal("EPWA", airport.IcaoCode);
        Assert.Equal(4326, airport.Location.SRID);
        Assert.Equal(20.9671, airport.Location.X);
        Assert.Equal(52.165699, airport.Location.Y);
    }
}