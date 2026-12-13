using System.Net;
using System.Net.Http;
using Railway.Stations.Overpass;
using Xunit;

namespace RailwayStations.Tests;

public class OverpassClientTests
{
    [Fact]
    public void BuildQuery_ValidCountry_ContainsRequiredFilters()
    {
        var query = OverpassClient.BuildQuery("PL");

        Assert.Contains("ISO3166-1", query);
        Assert.Contains("\"PL\"", query);
        Assert.Contains("node[\"railway\"=\"station\"]", query);
        Assert.Contains("relation[\"railway\"=\"station\"]", query);
        Assert.Contains("out center", query);
    }

    [Theory]
    [InlineData("")]
    [InlineData("POL")]
    [InlineData("1A")]
    [InlineData("P")]
    [InlineData("pl")]
    public void BuildQuery_InvalidCountry_ThrowsException(string code)
    {
        Assert.Throws<ArgumentException>(() =>
            OverpassClient.BuildQuery(code));
    }

    [Fact]
    public async Task GetStationsAsync_Success_ReturnsStations()
    {
        const string json = """
        {
          "elements": [
            {
              "type": "node",
              "id": 123,
              "lat": 52,
              "lon": 21,
              "tags": {"name": "Station"}
            }
          ]
        }
        """;

        using var http = CreateHttpClient(HttpStatusCode.OK, json);
        var client = new OverpassClient(http);

        var result = await client.GetStationsAsync("pl");

        var station = Assert.Single(result.Stations);

        Assert.Equal("PL", station.CountryCode);
        Assert.Equal("Station", station.Name);
    }

    [Theory]
    [InlineData(429)]
    [InlineData(500)]
    [InlineData(503)]
    public async Task GetStationsAsync_HttpError_ThrowsException(
        int statusCode)
    {
        using var http = CreateHttpClient(
            (HttpStatusCode)statusCode, "");

        var client = new OverpassClient(http);

        var exception = await Assert.ThrowsAsync<OverpassException>(
            () => client.GetStationsAsync("PL"));

        Assert.Contains(statusCode.ToString(), exception.Message);
    }

    private static HttpClient CreateHttpClient(
        HttpStatusCode statusCode, string body)
    {
        return new HttpClient(new FakeHttpHandler(statusCode, body))
        {
            BaseAddress = new Uri("https://example.test/api/")
        };
    }

    private sealed class FakeHttpHandler(
        HttpStatusCode statusCode, string body) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent(body)
            });
        }
    }
}
