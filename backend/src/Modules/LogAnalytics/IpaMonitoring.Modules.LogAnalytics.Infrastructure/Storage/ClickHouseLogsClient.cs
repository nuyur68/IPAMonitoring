using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;
using IpaMonitoring.Modules.LogAnalytics.Domain.Entities;
using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;
using IpaMonitoring.Modules.LogAnalytics.Infrastructure.Options;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Storage;

public sealed class ClickHouseLogsClient(HttpClient httpClient, ClickHouseConnectionOptions options)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<int> InsertEventsAsync(
        IReadOnlyCollection<LogEvent> events,
        CancellationToken cancellationToken)
    {
        if (events.Count == 0)
        {
            return 0;
        }

        var rows = events
            .Select(logEvent => JsonSerializer.Serialize(new ClickHouseLogEventRow(
                logEvent.Id,
                logEvent.Timestamp.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss.fff"),
                logEvent.Source,
                logEvent.Severity.ToString(),
                logEvent.Message,
                JsonSerializer.Serialize(logEvent.Tags, JsonOptions)), JsonOptions));

        var query =
            "INSERT INTO logs.log_events (event_id, timestamp, source, severity, message, tags_json) FORMAT JSONEachRow";

        await ExecuteAsync(query, string.Join('\n', rows), cancellationToken);

        return events.Count;
    }

    public async Task InsertBatchAsync(
        Guid batchId,
        DateTimeOffset enqueuedAt,
        DateTimeOffset processedAt,
        string source,
        int received,
        int parsed,
        int stored,
        int dropped,
        CancellationToken cancellationToken)
    {
        var row = JsonSerializer.Serialize(new ClickHouseBatchRow(
            batchId,
            enqueuedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss.fff"),
            processedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss.fff"),
            source,
            received,
            parsed,
            stored,
            dropped), JsonOptions);

        var query =
            "INSERT INTO logs.ingestion_batches (batch_id, enqueued_at, processed_at, source, received, parsed, stored, dropped) FORMAT JSONEachRow";

        await ExecuteAsync(query, row, cancellationToken);
    }

    public async Task<IReadOnlyCollection<LogEventDto>> GetRecentAsync(int take, CancellationToken cancellationToken)
    {
        var safeTake = Math.Clamp(take, 1, 1000);

        var query =
            $"SELECT event_id, toString(timestamp) AS timestamp, source, severity, message, tags_json FROM logs.log_events ORDER BY timestamp DESC LIMIT {safeTake} FORMAT JSON";

        var payload = await ExecuteWithResponseAsync(query, cancellationToken);

        using var document = JsonDocument.Parse(payload);

        if (!document.RootElement.TryGetProperty("data", out var dataElement) || dataElement.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var result = new List<LogEventDto>();

        foreach (var row in dataElement.EnumerateArray())
        {
            var idRaw = row.GetProperty("event_id").GetString() ?? Guid.NewGuid().ToString();
            var timestampRaw = row.GetProperty("timestamp").GetString() ?? DateTimeOffset.UtcNow.ToString("O");
            var source = row.GetProperty("source").GetString() ?? "unknown";
            var severityRaw = row.GetProperty("severity").GetString() ?? nameof(LogSeverity.Information);
            var message = row.GetProperty("message").GetString() ?? string.Empty;
            var tagsJson = row.GetProperty("tags_json").GetString() ?? "{}";

            _ = Guid.TryParse(idRaw, out var id);
            _ = DateTimeOffset.TryParse(timestampRaw, out var timestamp);

            if (!Enum.TryParse<LogSeverity>(severityRaw, true, out var severity))
            {
                severity = LogSeverity.Information;
            }

            var tags = JsonSerializer.Deserialize<Dictionary<string, string>>(tagsJson, JsonOptions)
                ?? new Dictionary<string, string>();

            result.Add(new LogEventDto(
                id == Guid.Empty ? Guid.NewGuid() : id,
                timestamp == default ? DateTimeOffset.UtcNow : timestamp,
                source,
                severity,
                message,
                tags));
        }

        return result;
    }

    private async Task ExecuteAsync(string query, string body, CancellationToken cancellationToken)
    {
        var url = BuildUrl(query);
        using var request = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

        ApplyAuth(request);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new InvalidOperationException($"ClickHouse command failed: {(int)response.StatusCode} - {errorBody}");
    }

    private async Task<string> ExecuteWithResponseAsync(string query, CancellationToken cancellationToken)
    {
        var url = BuildUrl(query);
        using var request = new HttpRequestMessage(HttpMethod.Post, url);

        ApplyAuth(request);

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"ClickHouse query failed: {(int)response.StatusCode} - {responseBody}");
        }

        return responseBody;
    }

    private string BuildUrl(string query)
    {
        return $"?database={Uri.EscapeDataString(options.Database)}&query={Uri.EscapeDataString(query)}";
    }

    private void ApplyAuth(HttpRequestMessage request)
    {
        var raw = $"{options.Username}:{options.Password}";
        var encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(raw));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", encoded);
    }

    private sealed record ClickHouseLogEventRow(
        [property: JsonPropertyName("event_id")] Guid EventId,
        [property: JsonPropertyName("timestamp")] string Timestamp,
        [property: JsonPropertyName("source")] string Source,
        [property: JsonPropertyName("severity")] string Severity,
        [property: JsonPropertyName("message")] string Message,
        [property: JsonPropertyName("tags_json")] string TagsJson);

    private sealed record ClickHouseBatchRow(
        [property: JsonPropertyName("batch_id")] Guid BatchId,
        [property: JsonPropertyName("enqueued_at")] string EnqueuedAt,
        [property: JsonPropertyName("processed_at")] string ProcessedAt,
        [property: JsonPropertyName("source")] string Source,
        [property: JsonPropertyName("received")] int Received,
        [property: JsonPropertyName("parsed")] int Parsed,
        [property: JsonPropertyName("stored")] int Stored,
        [property: JsonPropertyName("dropped")] int Dropped);
}
