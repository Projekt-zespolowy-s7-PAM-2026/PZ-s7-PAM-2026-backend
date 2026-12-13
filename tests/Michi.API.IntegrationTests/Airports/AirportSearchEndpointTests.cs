using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Airports.Contracts;

namespace Michi.API.IntegrationTests.Airports;

[Collection("Airport API PostGIS")]
public sealed class AirportSearchEndpointTests(
    AirportApiFixture fixture)
{
    private const string Endpoint = "/api/airports/search";

    private async Task<AirportSearchResponse[]> SearchAsync(
        string query)
    {
        var url = $"{Endpoint}?q={Uri.EscapeDataString(query)}";

        using var response = await fixture.Client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var results = await response.Content
            .ReadFromJsonAsync<AirportSearchResponse[]>();

        Assert.NotNull(results);

        return results!;
    }

    [Fact]
    public async Task Search_ByIata_ReturnsWarsawChopin()
    {
        var results = await SearchAsync("WAW");

        var airport = results[0];

        Assert.Equal("WAW", airport.IataCode);
        Assert.Equal("EPWA", airport.IcaoCode);
        Assert.Equal("Warsaw Chopin Airport", airport.Name);
        Assert.Equal(fixture.WarsawAirportId, airport.Id);
    }

    [Fact]
    public async Task Search_ByIcao_ReturnsWarsawChopin()
    {
        var results = await SearchAsync("EPWA");

        var airport = Assert.Single(results);

        Assert.Equal("WAW", airport.IataCode);
        Assert.Equal("EPWA", airport.IcaoCode);
    }

    [Fact]
    public async Task Search_ByCity_ReturnsMatchingAirports()
    {
        var results = await SearchAsync("London");

        var airport = Assert.Single(results);

        Assert.Equal("LHR", airport.IataCode);
        Assert.Equal("London", airport.City);
    }

    [Fact]
    public async Task Search_ByName_ReturnsMatchingAirport()
    {
        var results = await SearchAsync("Chopin");

        var airport = Assert.Single(results);

        Assert.Equal("WAW", airport.IataCode);
    }

    [Theory]
    [InlineData("waw")]
    [InlineData("WaW")]
    [InlineData("Waw")]
    public async Task Search_IsCaseInsensitive(string query)
    {
        var results = await SearchAsync(query);

        Assert.Equal("WAW", results[0].IataCode);
    }

    [Fact]
    public async Task Search_TrimsWhitespace()
    {
        var results = await SearchAsync("  WAW  ");

        Assert.Equal("WAW", results[0].IataCode);
    }

    [Fact]
    public async Task Search_UnknownQuery_ReturnsEmptyArray()
    {
        var results = await SearchAsync("ZZZZZZ");

        Assert.Empty(results);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    public async Task Search_EmptyQuery_ReturnsBadRequest(
        string query)
    {
        var url = $"{Endpoint}?q={Uri.EscapeDataString(query)}";

        using var response = await fixture.Client.GetAsync(url);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Search_MissingQuery_ReturnsBadRequest()
    {
        using var response =
            await fixture.Client.GetAsync(Endpoint);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Search_TooLongQuery_ReturnsBadRequest()
    {
        var query = new string('A', 101);

        using var response = await fixture.Client.GetAsync(
            $"{Endpoint}?q={query}");

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);
    }

    [Fact]
    public async Task Search_LimitsResultsToTwenty()
    {
        var results = await SearchAsync("airport");

        Assert.Equal(20, results.Length);
    }

    [Fact]
    public async Task Search_PrioritizesExactIataMatch()
    {
        var results = await SearchAsync("WAW");

        Assert.True(results.Length > 1);

        Assert.Equal("WAW", results[0].IataCode);

        Assert.Contains(
            results,
            airport => airport.IataCode == "ZZY");
    }

    [Fact]
    public async Task Search_SqlInjectionInput_IsTreatedAsText()
    {
        var results = await SearchAsync("' OR '1'='1");

        Assert.Empty(results);

        var validResults = await SearchAsync("WAW");

        Assert.Equal("WAW", validResults[0].IataCode);
    }

    [Fact]
    public async Task Search_MissingIcao_ReturnsNull()
    {
        var results = await SearchAsync("ZZX");

        var airport = Assert.Single(results);

        Assert.Null(airport.IcaoCode);
    }

    [Fact]
    public async Task Search_ReturnsCorrectCoordinates()
    {
        var results = await SearchAsync("EPWA");

        var airport = Assert.Single(results);

        Assert.Equal(52.165699, airport.Latitude, 6);
        Assert.Equal(20.9671, airport.Longitude, 6);
    }

    [Fact]
    public async Task Search_ReturnsCorrectCountry()
    {
        var results = await SearchAsync("EPWA");

        var airport = Assert.Single(results);

        Assert.Equal("PL", airport.Country);
    }

    [Fact]
    public async Task Search_ReturnsJsonArray()
    {
        using var response = await fixture.Client.GetAsync(
            $"{Endpoint}?q=EPWA");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Equal(
            "application/json",
            response.Content.Headers.ContentType?.MediaType);

        var content = await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(content);

        Assert.Equal(
            JsonValueKind.Array,
            document.RootElement.ValueKind);

        Assert.Equal(
            1,
            document.RootElement.GetArrayLength());

        Assert.Equal(
            "WAW",
            document.RootElement[0]
                .GetProperty("iataCode")
                .GetString());
    }
}
