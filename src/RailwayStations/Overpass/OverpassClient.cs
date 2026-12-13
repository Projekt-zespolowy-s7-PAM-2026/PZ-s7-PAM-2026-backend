using System.Text.Json;
using System.Text.RegularExpressions;

namespace Railway.Stations.Overpass;

public interface IOverpassClient
{
    Task<ParseResult> GetStationsAsync(string countryCode, CancellationToken ct = default);
}

public sealed partial class OverpassClient(HttpClient http) : IOverpassClient
{
    public async Task<ParseResult> GetStationsAsync(string countryCode, CancellationToken ct = default)
    {
        var code = countryCode.ToUpperInvariant();
        return OverpassParser.Parse(await QueryAsync(BuildQuery(code), ct), code);
    }

    // Lista kodow wszystkich krajow w OSM
    public async Task<IReadOnlyList<string>> GetCountryCodesAsync(CancellationToken ct = default)
    {
        const string query = """
            [out:json][timeout:180];
            relation["boundary"="administrative"]["admin_level"="2"]["ISO3166-1"];
            out tags;
            """;
        using var document = JsonDocument.Parse(await QueryAsync(query, ct));

        if (document.RootElement.TryGetProperty("remark", out var remark))
            throw new OverpassException($"Partial country list: {remark.GetString()}");

        return document.RootElement.GetProperty("elements").EnumerateArray()
            .Select(e => e.GetProperty("tags").GetProperty("ISO3166-1").GetString()!)
            .Where(code => CountryCodeRegex().IsMatch(code))
            .Distinct()
            .Order()
            .ToList();
    }

    private async Task<string> QueryAsync(string query, CancellationToken ct)
    {
        using var content = new FormUrlEncodedContent([new("data", query)]);
        using var response = await http.PostAsync("interpreter", content, ct);

        if (!response.IsSuccessStatusCode)
            throw new OverpassException($"Overpass returned HTTP {(int)response.StatusCode}.");

        return await response.Content.ReadAsStringAsync(ct);
    }

    public static string BuildQuery(string countryCode)
    {
        if (!CountryCodeRegex().IsMatch(countryCode))
            throw new ArgumentException("Expected ISO 3166-1 alpha-2 code.", nameof(countryCode));

        return $"""
            [out:json][timeout:180];
            area["ISO3166-1"="{countryCode}"]["admin_level"="2"]->.country;
            (
              node["railway"="station"](area.country);
              relation["railway"="station"](area.country);
            );
            out center;
            """;
    }

    [GeneratedRegex(@"\A[A-Z]{2}\z")]
    private static partial Regex CountryCodeRegex();
}