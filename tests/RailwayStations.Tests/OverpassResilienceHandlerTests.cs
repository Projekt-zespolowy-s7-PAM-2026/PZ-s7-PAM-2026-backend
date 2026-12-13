using System.Net;
using System.Net.Http.Headers;
using Railway.Stations.Overpass;

namespace RailwayStations.Tests;

public sealed class OverpassResilienceHandlerTests
{
    private static OverpassResilienceOptions Options(int retries = 4) =>
        new()
        {
            MaxRetries = retries,
            BaseDelay = TimeSpan.FromSeconds(5),
            MaxDelay = TimeSpan.FromMinutes(2),
            MinRequestInterval = TimeSpan.Zero
        };

    [Theory]
    [InlineData(429)]
    [InlineData(408)]
    [InlineData(500)]
    [InlineData(503)]
    public async Task RetriesTransientHttpErrors(int status)
    {
        var inner = new FakeHandler(
            (HttpStatusCode)status,
            HttpStatusCode.OK);

        var handler = new OverpassResilienceHandler(
            Options(),
            (_, _) => Task.CompletedTask)
        {
            InnerHandler = inner
        };

        using var client = new HttpClient(handler);
        using var response = await client.GetAsync(
            "https://example.test/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(2, inner.Calls);
    }

    [Fact]
    public async Task DoesNotRetryBadRequest()
    {
        var inner = new FakeHandler(HttpStatusCode.BadRequest);

        var handler = new OverpassResilienceHandler(
            Options(),
            (_, _) => Task.CompletedTask)
        {
            InnerHandler = inner
        };

        using var client = new HttpClient(handler);
        using var response = await client.GetAsync(
            "https://example.test/");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(1, inner.Calls);
    }

    [Fact]
    public async Task RespectsMaximumRetries()
    {
        var inner = new FakeHandler(
            HttpStatusCode.ServiceUnavailable);

        var handler = new OverpassResilienceHandler(
            Options(2),
            (_, _) => Task.CompletedTask)
        {
            InnerHandler = inner
        };

        using var client = new HttpClient(handler);
        using var response = await client.GetAsync(
            "https://example.test/");

        Assert.Equal(HttpStatusCode.ServiceUnavailable,
            response.StatusCode);

        Assert.Equal(3, inner.Calls);
    }

    [Fact]
    public async Task UsesExponentialBackoff()
    {
        var delays = new List<TimeSpan>();

        var inner = new FakeHandler(
            HttpStatusCode.ServiceUnavailable,
            HttpStatusCode.ServiceUnavailable,
            HttpStatusCode.OK);

        var handler = new OverpassResilienceHandler(
            Options(),
            (delay, _) =>
            {
                delays.Add(delay);
                return Task.CompletedTask;
            })
        {
            InnerHandler = inner
        };

        using var client = new HttpClient(handler);
        using var response = await client.GetAsync(
            "https://example.test/");

        Assert.Equal(2, delays.Count);
        Assert.InRange(delays[0].TotalSeconds, 5, 6);
        Assert.InRange(delays[1].TotalSeconds, 10, 12);
    }

    [Fact]
    public async Task RespectsRetryAfterHeader()
    {
        var delays = new List<TimeSpan>();

        var inner = new FakeHandler(
            HttpStatusCode.TooManyRequests,
            HttpStatusCode.OK)
        {
            RetryAfter = TimeSpan.FromSeconds(30)
        };

        var handler = new OverpassResilienceHandler(
            Options(),
            (delay, _) =>
            {
                delays.Add(delay);
                return Task.CompletedTask;
            })
        {
            InnerHandler = inner
        };

        using var client = new HttpClient(handler);
        using var response = await client.GetAsync(
            "https://example.test/");

        Assert.Single(delays);
        Assert.Equal(TimeSpan.FromSeconds(30), delays[0]);
    }

    [Fact]
    public async Task RespectsCancellation()
    {
        var inner = new FakeHandler(HttpStatusCode.OK);

        var handler = new OverpassResilienceHandler(
            Options())
        {
            InnerHandler = inner
        };

        using var client = new HttpClient(handler);
        using var cts = new CancellationTokenSource();

        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.GetAsync(
                "https://example.test/", cts.Token));

        Assert.Equal(0, inner.Calls);
    }

    private sealed class FakeHandler(
        params HttpStatusCode[] statuses) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        public TimeSpan? RetryAfter { get; init; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var index = Math.Min(Calls, statuses.Length - 1);
            Calls++;

            var response = new HttpResponseMessage(statuses[index])
            {
                Content = new StringContent("{}")
            };

            if (RetryAfter is { } retryAfter)
            {
                response.Headers.RetryAfter =
                    new RetryConditionHeaderValue(retryAfter);
            }

            return Task.FromResult(response);
        }
    }
}
