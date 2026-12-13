using System.Net;

namespace Railway.Stations.Overpass;

public sealed record OverpassResilienceOptions
{
    public int MaxRetries { get; init; } = 4;
    public TimeSpan BaseDelay { get; init; } = TimeSpan.FromSeconds(5);
    public TimeSpan MaxDelay { get; init; } = TimeSpan.FromMinutes(2);
    public TimeSpan MinRequestInterval { get; init; } = TimeSpan.FromSeconds(2);
    public TimeSpan AttemptTimeout { get; init; } = TimeSpan.FromSeconds(200);
}

public sealed class OverpassResilienceHandler(
    OverpassResilienceOptions options,
    Func<TimeSpan, CancellationToken, Task>? delay = null,
    TimeProvider? timeProvider = null) : DelegatingHandler
{
    private readonly Func<TimeSpan, CancellationToken, Task> _delay = delay ?? Task.Delay;
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private long? _lastAttempt;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        await _gate.WaitAsync(ct);
        try
        {
            for (var attempt = 0; ; attempt++)
            {
                await ThrottleAsync(ct);
                var last = attempt >= options.MaxRetries;
                TimeSpan? retryAfter = null;

                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(options.AttemptTimeout);
                HttpResponseMessage? response = null;
                try
                {
                    response = await base.SendAsync(request, timeout.Token);
                    await response.Content.LoadIntoBufferAsync(timeout.Token);

                    if (last || !IsTransient(response.StatusCode))
                        return response;

                    retryAfter = response.Headers.RetryAfter?.Delta
                        ?? response.Headers.RetryAfter?.Date - _time.GetUtcNow();
                    response.Dispose();
                }
                catch (Exception ex) when (
                    !last && !ct.IsCancellationRequested &&
                    ex is HttpRequestException or IOException or OperationCanceledException)
                {
                    response?.Dispose();
                }

                await _delay(Backoff(attempt, retryAfter), ct);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task ThrottleAsync(CancellationToken ct)
    {
        if (_lastAttempt is { } previous)
        {
            var wait = options.MinRequestInterval - _time.GetElapsedTime(previous);
            if (wait > TimeSpan.Zero)
                await _delay(wait, ct);
        }
        _lastAttempt = _time.GetTimestamp();
    }

    private TimeSpan Backoff(int attempt, TimeSpan? retryAfter)
    {
        if (retryAfter is { } fromServer && fromServer > TimeSpan.Zero)
            return fromServer;

        var exponential = options.BaseDelay.TotalMilliseconds * Math.Pow(2, attempt);
        var jitter = 1 + Random.Shared.NextDouble() * 0.2;
        return TimeSpan.FromMilliseconds(Math.Min(exponential * jitter, options.MaxDelay.TotalMilliseconds));
    }

    private static bool IsTransient(HttpStatusCode status) =>
        status is HttpStatusCode.TooManyRequests or HttpStatusCode.RequestTimeout or >= HttpStatusCode.InternalServerError;
}