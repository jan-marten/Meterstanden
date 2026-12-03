using System.Net;

namespace Meterstand.Services;

public sealed record P1MonitorRequestStatus(
    string Phase,
    int Attempt,
    int RetryCount,
    int RetryNumber,
    int TimeoutSeconds,
    int SecondsRemaining);

public sealed class P1MonitorClient
{
    public const int RetryCount = 5;
    public const int TimeoutSeconds = 5;
    private readonly HttpClient _client;
    private readonly ILogger<P1MonitorClient> _logger;
    private readonly string _baseUrl;

    public event Action<P1MonitorRequestStatus>? StatusChanged;

    public P1MonitorClient(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<P1MonitorClient> logger)
    {
        _client = httpClientFactory.CreateClient("P1Monitor");
        _client.Timeout = TimeSpan.FromSeconds(TimeoutSeconds);
        _logger = logger;
        _baseUrl = (configuration["P1Monitor:BaseUrl"] ?? "http://nas.local:8010").TrimEnd('/');
    }

    public async Task<string> GetPowerGasHourAsync(DateOnly date)
    {
        var startDateTime = new DateTime(date.Year, date.Month, date.Day, 18, 0, 0);
        var starttimeParam = Uri.EscapeDataString(startDateTime.ToString("yyyy-MM-dd HH:mm:ss"));
        var url = $"{_baseUrl}/api/v1/powergas/hour?limit=1&sort=asc&starttime={starttimeParam}";

        for (var attempt = 1; attempt <= RetryCount; attempt++)
        {
            PublishStatus("Connecting", attempt, attempt - 1, TimeoutSeconds);

            try
            {
                var response = await GetWithCountdownAsync(url, attempt);

                if (IsTransientStatus(response.StatusCode) && attempt < RetryCount)
                {
                    response.Dispose();
                    await DelayAsync(attempt, attempt, url);
                    continue;
                }

                response.EnsureSuccessStatusCode();
                var content = await response.Content.ReadAsStringAsync();
                PublishStatus("Loaded", attempt, attempt - 1, 0);
                return content;
            }
            catch (HttpRequestException ex) when (attempt < RetryCount)
            {
                _logger.LogWarning(
                    ex,
                    "P1-Monitor request failed (attempt {Attempt}/{RetryCount}): {Url}",
                    attempt,
                    RetryCount,
                    url);
                await DelayAsync(attempt, attempt, url);
            }
            catch (TaskCanceledException ex) when (attempt < RetryCount)
            {
                _logger.LogWarning(
                    ex,
                    "P1-Monitor request timed out (attempt {Attempt}/{RetryCount}): {Url}",
                    attempt,
                    RetryCount,
                    url);
                await DelayAsync(attempt, attempt, url);
            }
        }

        PublishStatus("Unavailable", RetryCount, RetryCount - 1, 0);
        throw new HttpRequestException($"P1-Monitor remained unavailable after {RetryCount} attempts: {url}");
    }

    private async Task<HttpResponseMessage> GetWithCountdownAsync(string url, int attempt)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var requestTask = _client.GetAsync(url);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (!requestTask.IsCompleted)
        {
            await timer.WaitForNextTickAsync();
            var elapsed = (int)stopwatch.Elapsed.TotalSeconds;
            var remaining = Math.Max(0, TimeoutSeconds - elapsed);
            PublishStatus("Connecting", attempt, attempt - 1, remaining);
        }

        stopwatch.Stop();
        return await requestTask;
    }

    private async Task DelayAsync(int attempt, int retryNumber, string url)
    {
        var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt - 1));
        _logger.LogInformation(
            "Retrying P1-Monitor request in {DelaySeconds}s: {Url}",
            delay.TotalSeconds,
            url);

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        var remaining = (int)Math.Ceiling(delay.TotalSeconds);
        while (remaining > 0)
        {
            PublishStatus("Waiting to retry", attempt, retryNumber, remaining);
            await timer.WaitForNextTickAsync();
            remaining = Math.Max(0, (int)Math.Ceiling(delay.TotalSeconds - stopwatch.Elapsed.TotalSeconds));
        }
    }

    private void PublishStatus(
        string phase,
        int attempt,
        int retryNumber,
        int secondsRemaining)
    {
        StatusChanged?.Invoke(new P1MonitorRequestStatus(
            phase,
            attempt,
            RetryCount,
            retryNumber,
            TimeoutSeconds,
            secondsRemaining));
    }

    private static bool IsTransientStatus(HttpStatusCode statusCode)
    {
        return statusCode is HttpStatusCode.RequestTimeout
            or HttpStatusCode.TooManyRequests
            || (int)statusCode >= 500;
    }
}
