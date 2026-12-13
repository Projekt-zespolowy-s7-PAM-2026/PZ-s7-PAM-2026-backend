namespace Railway.Stations.Overpass;

public static class OverpassClientFactory
{
    public static HttpClient CreateHttpClient()
    {
        var handler = new OverpassResilienceHandler(new OverpassResilienceOptions())
        {
            InnerHandler = new SocketsHttpHandler { AutomaticDecompression = System.Net.DecompressionMethods.All }
        };
        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://overpass-api.de/api/"),
            Timeout = Timeout.InfiniteTimeSpan
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("RailwayStationsImporter/0.1");
        return client;
    }
}