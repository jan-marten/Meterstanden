using System.Net;
using System.Text.Json;
using Meterstand.Models;

namespace Meterstand.Services;

public sealed class P1MonitorClient(
    HttpClient client,
    IConfiguration configuration,
    ILogger<P1MonitorClient> logger)
{
    public const int MaximumRetries = 5;
    public const int InitialRetryDelaySeconds = 5;

    private readonly string _baseUrl =
        (configuration["P1Monitor:BaseUrl"] ?? "http://nas.local:8010").TrimEnd('/');

    public async Task<GasPowerDto?> GetPowerGasHourAsync(
        DateOnly date,
        Func<string, Task>? statusChanged = null,
        CancellationToken cancellationToken = default)
    {
        var startDateTime = new DateTime(date.Year, date.Month, date.Day, 18, 0, 0);
        var starttimeParam = Uri.EscapeDataString(startDateTime.ToString("yyyy-MM-dd HH:mm:ss"));
        var url = $"{_baseUrl}/api/v1/powergas/hour?limit=1&sort=asc&starttime={starttimeParam}";

        await PublishStatusAsync(statusChanged, "Loading data...");

        for (var retryNumber = 0; retryNumber <= MaximumRetries; retryNumber++)
        {
            try
            {
                using var response = await client.GetAsync(url, cancellationToken);
                response.EnsureSuccessStatusCode();

                var content = await response.Content.ReadAsStringAsync(cancellationToken);
                return ParseResponse(content);
            }
            catch (HttpRequestException ex) when (retryNumber < MaximumRetries && IsTransient(ex))
            {
                await RetryAsync(url, retryNumber + 1, ex, statusChanged, cancellationToken);
            }
            catch (TaskCanceledException ex) when (
                retryNumber < MaximumRetries &&
                !cancellationToken.IsCancellationRequested)
            {
                await RetryAsync(url, retryNumber + 1, ex, statusChanged, cancellationToken);
            }
            catch (HttpRequestException ex) when (retryNumber == MaximumRetries && IsTransient(ex))
            {
                throw new HttpRequestException(
                    $"P1-Monitor remained unavailable after {MaximumRetries} retries.",
                    ex,
                    ex.StatusCode);
            }
            catch (TaskCanceledException ex) when (
                retryNumber == MaximumRetries &&
                !cancellationToken.IsCancellationRequested)
            {
                throw new HttpRequestException(
                    $"P1-Monitor remained unavailable after {MaximumRetries} retries.",
                    ex);
            }
        }

        throw new InvalidOperationException("P1-Monitor retry loop completed unexpectedly.");
    }

    private async Task RetryAsync(
        string url,
        int retryNumber,
        Exception exception,
        Func<string, Task>? statusChanged,
        CancellationToken cancellationToken)
    {
        var delay = TimeSpan.FromSeconds(InitialRetryDelaySeconds * retryNumber);

        logger.LogWarning(
            exception,
            "P1-Monitor request failed. Retrying in {DelaySeconds}s (retry {RetryNumber}/{MaximumRetries}): {Url}",
            delay.TotalSeconds,
            retryNumber,
            MaximumRetries,
            url);

        await PublishStatusAsync(
            statusChanged,
            $"Loading data... (retrying {retryNumber})");
        await Task.Delay(delay, cancellationToken);
    }

    private static Task PublishStatusAsync(
        Func<string, Task>? statusChanged,
        string message)
    {
        return statusChanged?.Invoke(message) ?? Task.CompletedTask;
    }

    private static bool IsTransient(HttpRequestException exception)
    {
        return exception.StatusCode is null
            or HttpStatusCode.RequestTimeout
            or HttpStatusCode.TooManyRequests
            || exception.StatusCode is HttpStatusCode code && (int)code >= 500;
    }

    private static GasPowerDto? ParseResponse(string content)
    {
        var jsonArrayText = content;
        if (!string.IsNullOrWhiteSpace(content) &&
            content.Length >= 2 &&
            content[0] == '"' &&
            content[^1] == '"')
        {
            jsonArrayText = JsonSerializer.Deserialize<string>(content) ?? content;
        }

        using var document = JsonDocument.Parse(jsonArrayText);
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (var row in document.RootElement.EnumerateArray())
        {
            if (row.ValueKind != JsonValueKind.Array)
            {
                continue;
            }

            var values = row.EnumerateArray().ToArray();
            return new GasPowerDto
            {
                TimestampLocal = GetString(values, 0),
                TimestampUtc = GetInt64(values, 1),
                ConsumptionKwhLow = GetDecimal(values, 2),
                ConsumptionKwhHigh = GetDecimal(values, 3),
                ProductionKwhLow = GetDecimal(values, 4),
                ProductionKwhHigh = GetDecimal(values, 5),
                ConsumptionDeltaKwh = GetDecimal(values, 6),
                ProductionDeltaKwh = GetDecimal(values, 7),
                TariffCode = GetString(values, 8),
                ConsumptionGasM3 = GetDecimal(values, 9),
                ConsumptionGasDeltaM3 = GetDecimal(values, 10)
            };
        }

        return null;
    }

    private static string? GetString(JsonElement[] values, int index)
    {
        return values.Length > index && values[index].ValueKind == JsonValueKind.String
            ? values[index].GetString()
            : null;
    }

    private static long? GetInt64(JsonElement[] values, int index)
    {
        return values.Length > index && values[index].ValueKind == JsonValueKind.Number
            ? values[index].GetInt64()
            : null;
    }

    private static decimal? GetDecimal(JsonElement[] values, int index)
    {
        return values.Length > index && values[index].ValueKind == JsonValueKind.Number
            ? Convert.ToDecimal(values[index].GetDouble())
            : null;
    }
}
