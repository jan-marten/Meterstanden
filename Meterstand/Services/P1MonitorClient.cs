using System.Net;

namespace Meterstand.Services;

public sealed class P1MonitorClient
{
    private const int RetryCount = 5;
    private readonly HttpClient _client;
    private readonly ILogger<P1MonitorClient> _logger;
    private readonly string _baseUrl;

    public P1MonitorClient(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<P1MonitorClient> logger)
    {
        _client = httpClientFactory.CreateClient("P1Monitor");
        _client.Timeout = TimeSpan.FromSeconds(5);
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
            try
            {
                var response = await _client.GetAsync(url);

                if (IsTransientStatus(response.StatusCode) && attempt < RetryCount)
                {
                    response.Dispose();
                    await DelayAsync(attempt, url);
                    continue;
                }

                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync();
            }
            catch (HttpRequestException ex) when (attempt < RetryCount)
            {
                _logger.LogWarning(
                    ex,
                    "P1-Monitor request failed (attempt {Attempt}/{RetryCount}): {Url}",
                    attempt,
                    RetryCount,
                    url);
                await DelayAsync(attempt, url);
            }
            catch (TaskCanceledException ex) when (attempt < RetryCount)
            {
                _logger.LogWarning(
                    ex,
                    "P1-Monitor request timed out (attempt {Attempt}/{RetryCount}): {Url}",
                    attempt,
                    RetryCount,
                    url);
                await DelayAsync(attempt, url);
            }
        }

        throw new HttpRequestException($"P1-Monitor remained unavailable after {RetryCount} attempts: {url}");
    }

    private async Task DelayAsync(int attempt, string url)
    {
        var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt - 1));
        _logger.LogInformation(
            "Retrying P1-Monitor request in {DelaySeconds}s: {Url}",
            delay.TotalSeconds,
            url);
        await Task.Delay(delay);
    }

    private static bool IsTransientStatus(HttpStatusCode statusCode)
    {
        return statusCode is HttpStatusCode.RequestTimeout
            or HttpStatusCode.TooManyRequests
            || (int)statusCode >= 500;
    }
}
