using Airports.OurAirports;

namespace Airports.Tests;

public sealed class AirportCsvParserTests
{
    private const string Header =
        "id,type,name,latitude_deg,longitude_deg," +
        "iso_country,municipality,scheduled_service," +
        "icao_code,iata_code";

    private static AirportParseResult Parse(params string[] rows)
    {
        using var reader = new StringReader(
            Header + "\n" + string.Join("\n", rows));

        return AirportCsvParser.Parse(reader);
    }

    [Fact]
    public void Parse_ShouldAcceptWarsawChopinAirport()
    {
        var result = Parse(
            "2637,large_airport,Warsaw Chopin Airport," +
            "52.165699,20.9671,PL,Warsaw,yes,EPWA,WAW");

        var airport = Assert.Single(result.Airports);

        Assert.Equal(2637L, airport.OurAirportsId);
        Assert.Equal("WAW", airport.IataCode);
        Assert.Equal("EPWA", airport.IcaoCode);
        Assert.Equal("PL", airport.Country);
        Assert.Equal("Warsaw", airport.City);
        Assert.Equal(4326, airport.Location.SRID);
        Assert.Equal(20.9671, airport.Location.X);
        Assert.Equal(52.165699, airport.Location.Y);
        Assert.Equal(0, result.Skipped);
    }

    [Theory]
    [InlineData("large_airport")]
    [InlineData("medium_airport")]
    [InlineData("small_airport")]
    public void Parse_ShouldAcceptSupportedAirportTypes(
        string type)
    {
        var result = Parse(
            $"1,{type},Test Airport," +
            "52,21,PL,Warsaw,yes,EPWA,WAW");

        Assert.Single(result.Airports);
    }

    [Theory]
    [InlineData("closed")]
    [InlineData("heliport")]
    [InlineData("balloonport")]
    [InlineData("seaplane_base")]
    public void Parse_ShouldRejectUnsupportedAirportTypes(
        string type)
    {
        var result = Parse(
            $"1,{type},Test Airport," +
            "52,21,PL,Warsaw,yes,EPWA,WAW");

        Assert.Empty(result.Airports);
        Assert.Equal(1, result.Skipped);
    }

    [Fact]
    public void Parse_ShouldRejectAirportWithoutScheduledService()
    {
        var result = Parse(
            "1,small_airport,Private Airport," +
            "52,21,PL,Warsaw,no,EPWA,WAW");

        Assert.Empty(result.Airports);
        Assert.Equal(1, result.Skipped);
    }

    [Theory]
    [InlineData("")]
    [InlineData("WA")]
    [InlineData("WAWA")]
    [InlineData("123")]
    [InlineData("W1W")]
    public void Parse_ShouldRejectInvalidIataCode(string code)
    {
        var result = Parse(
            "1,large_airport,Test Airport," +
            $"52,21,PL,Warsaw,yes,EPWA,{code}");

        Assert.Empty(result.Airports);
        Assert.Equal(1, result.Skipped);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ABC")]
    [InlineData("1234")]
    public void Parse_ShouldAcceptAirportWithoutValidIcao(
        string code)
    {
        var result = Parse(
            "1,medium_airport,Regional Airport," +
            $"52,21,PL,Warsaw,yes,{code},WAW");

        var airport = Assert.Single(result.Airports);

        Assert.Null(airport.IcaoCode);
    }

    [Theory]
    [InlineData(91, 21)]
    [InlineData(-91, 21)]
    [InlineData(52, 181)]
    [InlineData(52, -181)]
    public void Parse_ShouldRejectInvalidCoordinates(
        int latitude,
        int longitude)
    {
        var result = Parse(
            "1,large_airport,Test Airport," +
            $"{latitude},{longitude},PL,Warsaw,yes,EPWA,WAW");

        Assert.Empty(result.Airports);
        Assert.Equal(1, result.Skipped);
    }

    [Theory]
    [InlineData("PL", "WAW", "EPWA")]
    [InlineData("US", "JFK", "KJFK")]
    [InlineData("JP", "HND", "RJTT")]
    [InlineData("AU", "SYD", "YSSY")]
    [InlineData("ZA", "JNB", "FAOR")]
    [InlineData("BR", "GRU", "SBGR")]
    public void Parse_ShouldAcceptAirportsWorldwide(
        string country,
        string iata,
        string icao)
    {
        var result = Parse(
            "1,large_airport,Test Airport," +
            $"10,20,{country},Test City,yes,{icao},{iata}");

        var airport = Assert.Single(result.Airports);

        Assert.Equal(country, airport.Country);
        Assert.Equal(iata, airport.IataCode);
        Assert.Equal(icao, airport.IcaoCode);
    }

    [Fact]
    public void Parse_ShouldDeduplicateSourceIdentifiers()
    {
        var result = Parse(
            "1,large_airport,Old Name," +
            "52,21,PL,Warsaw,yes,EPWA,WAW",

            "1,large_airport,Updated Name," +
            "52,21,PL,Warsaw,yes,EPWA,WAW");

        var airport = Assert.Single(result.Airports);

        Assert.Equal("Updated Name", airport.Name);
        Assert.Equal(1, result.Skipped);
    }
}