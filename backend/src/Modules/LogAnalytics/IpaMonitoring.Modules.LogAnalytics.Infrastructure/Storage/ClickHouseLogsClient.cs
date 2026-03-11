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
    private static readonly SemaphoreSlim SchemaInitLock = new(1, 1);
    private static volatile bool schemaReady;

    public async Task<int> InsertEventsAsync(
        IReadOnlyCollection<LogEvent> events,
        CancellationToken cancellationToken)
    {
        if (events.Count == 0)
        {
            return 0;
        }

        await EnsureSchemaAsync(cancellationToken);

        var rows = events.Select(logEvent => JsonSerializer.Serialize(new ClickHouseLogEventRow(
            logEvent.Id,
            logEvent.Timestamp.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss.fff"),
            logEvent.Source,
            logEvent.Severity.ToString(),
            logEvent.Vendor,
            logEvent.Parser,
            logEvent.EventCode,
            logEvent.Hostname ?? string.Empty,
            logEvent.DeviceIp ?? string.Empty,
            logEvent.Message,
            logEvent.Correlation.DeviceId ?? string.Empty,
            logEvent.Correlation.DeviceName ?? string.Empty,
            logEvent.Correlation.RegionName ?? string.Empty,
            logEvent.Correlation.DatacenterName ?? string.Empty,
            logEvent.Correlation.RackName ?? string.Empty,
            logEvent.Correlation.IpAddress ?? string.Empty,
            logEvent.Correlation.Prefix ?? string.Empty,
            logEvent.Correlation.Confidence,
            logEvent.Correlation.Strategy,
            logEvent.AiInsight.Category,
            logEvent.AiInsight.Summary,
            logEvent.AiInsight.RecommendedAction,
            logEvent.AiInsight.Confidence,
            logEvent.AiInsight.Model,
            JsonSerializer.Serialize(logEvent.Tags, JsonOptions)), JsonOptions));

        var query =
            """
            INSERT INTO logs.log_events (
                event_id,
                timestamp,
                source,
                severity,
                vendor,
                parser,
                event_code,
                hostname,
                device_ip,
                message,
                correlation_device_id,
                correlation_device_name,
                correlation_region_name,
                correlation_datacenter_name,
                correlation_rack_name,
                correlation_ip_address,
                correlation_prefix,
                correlation_confidence,
                correlation_strategy,
                ai_category,
                ai_summary,
                ai_recommended_action,
                ai_confidence,
                ai_model,
                tags_json
            ) FORMAT JSONEachRow
            """;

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
        await EnsureSchemaAsync(cancellationToken);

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

    public async Task<IReadOnlyCollection<LogEventDto>> GetRecentAsync(
        int take,
        string? query,
        string? deviceId,
        CancellationToken cancellationToken)
    {
        await EnsureSchemaAsync(cancellationToken);

        var safeTake = Math.Clamp(take, 1, 5000);
        var whereParts = new List<string>();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var safeQuery = EscapeSqlString(query.Trim());
            whereParts.Add(
                """
                (
                    positionCaseInsensitiveUTF8(message, '{safeQuery}') > 0
                    OR positionCaseInsensitiveUTF8(source, '{safeQuery}') > 0
                    OR positionCaseInsensitiveUTF8(vendor, '{safeQuery}') > 0
                    OR positionCaseInsensitiveUTF8(parser, '{safeQuery}') > 0
                    OR positionCaseInsensitiveUTF8(event_code, '{safeQuery}') > 0
                    OR positionCaseInsensitiveUTF8(hostname, '{safeQuery}') > 0
                    OR positionCaseInsensitiveUTF8(device_ip, '{safeQuery}') > 0
                    OR positionCaseInsensitiveUTF8(correlation_device_name, '{safeQuery}') > 0
                    OR positionCaseInsensitiveUTF8(correlation_region_name, '{safeQuery}') > 0
                    OR positionCaseInsensitiveUTF8(correlation_datacenter_name, '{safeQuery}') > 0
                    OR positionCaseInsensitiveUTF8(correlation_rack_name, '{safeQuery}') > 0
                    OR positionCaseInsensitiveUTF8(correlation_ip_address, '{safeQuery}') > 0
                    OR positionCaseInsensitiveUTF8(correlation_prefix, '{safeQuery}') > 0
                    OR positionCaseInsensitiveUTF8(ai_summary, '{safeQuery}') > 0
                )
                """.Replace("{safeQuery}", safeQuery, StringComparison.Ordinal));
        }

        if (!string.IsNullOrWhiteSpace(deviceId))
        {
            whereParts.Add($"correlation_device_id = '{EscapeSqlString(deviceId.Trim())}'");
        }

        var whereClause = whereParts.Count > 0
            ? $"WHERE {string.Join(" AND ", whereParts)}"
            : string.Empty;

        var selectQuery =
            $$"""
            SELECT
                event_id,
                toString(timestamp) AS timestamp,
                source,
                severity,
                vendor,
                parser,
                event_code,
                hostname,
                device_ip,
                message,
                correlation_device_id,
                correlation_device_name,
                correlation_region_name,
                correlation_datacenter_name,
                correlation_rack_name,
                correlation_ip_address,
                correlation_prefix,
                correlation_confidence,
                correlation_strategy,
                ai_category,
                ai_summary,
                ai_recommended_action,
                ai_confidence,
                ai_model,
                tags_json
            FROM logs.log_events
            {{whereClause}}
            ORDER BY timestamp DESC
            LIMIT {{safeTake}}
            FORMAT JSON
            """;

        var payload = await ExecuteWithResponseAsync(selectQuery, cancellationToken);
        return DeserializeEvents(payload);
    }

    public async Task<LogEventDto?> GetByIdAsync(Guid eventId, CancellationToken cancellationToken)
    {
        await EnsureSchemaAsync(cancellationToken);

        var selectQuery =
            $$"""
            SELECT
                event_id,
                toString(timestamp) AS timestamp,
                source,
                severity,
                vendor,
                parser,
                event_code,
                hostname,
                device_ip,
                message,
                correlation_device_id,
                correlation_device_name,
                correlation_region_name,
                correlation_datacenter_name,
                correlation_rack_name,
                correlation_ip_address,
                correlation_prefix,
                correlation_confidence,
                correlation_strategy,
                ai_category,
                ai_summary,
                ai_recommended_action,
                ai_confidence,
                ai_model,
                tags_json
            FROM logs.log_events
            WHERE event_id = '{{eventId}}'
            LIMIT 1
            FORMAT JSON
            """;

        var payload = await ExecuteWithResponseAsync(selectQuery, cancellationToken);
        return DeserializeEvents(payload).FirstOrDefault();
    }

    private IReadOnlyCollection<LogEventDto> DeserializeEvents(string payload)
    {
        using var document = JsonDocument.Parse(payload);
        if (!document.RootElement.TryGetProperty("data", out var dataElement) || dataElement.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var result = new List<LogEventDto>();
        foreach (var row in dataElement.EnumerateArray())
        {
            var idRaw = GetString(row, "event_id", Guid.NewGuid().ToString());
            var timestampRaw = GetString(row, "timestamp", DateTimeOffset.UtcNow.ToString("O"));
            var source = GetString(row, "source", "unknown");
            var severityRaw = GetString(row, "severity", nameof(LogSeverity.Information));
            var vendor = GetString(row, "vendor", "Generic");
            var parser = GetString(row, "parser", "generic-line");
            var eventCode = GetString(row, "event_code", "N/A");
            var hostname = NullIfEmpty(GetString(row, "hostname", string.Empty));
            var deviceIp = NullIfEmpty(GetString(row, "device_ip", string.Empty));
            var message = GetString(row, "message", string.Empty);
            var tagsJson = GetString(row, "tags_json", "{}");

            _ = Guid.TryParse(idRaw, out var id);
            _ = DateTimeOffset.TryParse(timestampRaw, out var timestamp);

            if (!Enum.TryParse<LogSeverity>(severityRaw, true, out var severity))
            {
                severity = LogSeverity.Information;
            }

            var correlation = new LogCorrelationDto(
                NullIfEmpty(GetString(row, "correlation_device_id", string.Empty)),
                NullIfEmpty(GetString(row, "correlation_device_name", string.Empty)),
                NullIfEmpty(GetString(row, "correlation_region_name", string.Empty)),
                NullIfEmpty(GetString(row, "correlation_datacenter_name", string.Empty)),
                NullIfEmpty(GetString(row, "correlation_rack_name", string.Empty)),
                NullIfEmpty(GetString(row, "correlation_ip_address", string.Empty)),
                NullIfEmpty(GetString(row, "correlation_prefix", string.Empty)),
                GetDouble(row, "correlation_confidence", 0),
                GetString(row, "correlation_strategy", "unmatched"));

            var aiInsight = new LogAiInsightDto(
                GetString(row, "ai_category", "unknown"),
                GetString(row, "ai_summary", string.Empty),
                GetString(row, "ai_recommended_action", string.Empty),
                GetDouble(row, "ai_confidence", 0.5),
                GetString(row, "ai_model", "heuristic-v1"));

            var tags = JsonSerializer.Deserialize<Dictionary<string, string>>(tagsJson, JsonOptions)
                ?? new Dictionary<string, string>();

            result.Add(new LogEventDto(
                id == Guid.Empty ? Guid.NewGuid() : id,
                timestamp == default ? DateTimeOffset.UtcNow : timestamp,
                source,
                severity,
                vendor,
                parser,
                eventCode,
                hostname,
                deviceIp,
                message,
                correlation,
                aiInsight,
                tags));
        }

        return result;
    }

    private async Task EnsureSchemaAsync(CancellationToken cancellationToken)
    {
        if (schemaReady)
        {
            return;
        }

        await SchemaInitLock.WaitAsync(cancellationToken);
        try
        {
            if (schemaReady)
            {
                return;
            }

            await ExecuteAsync(
                """
                CREATE DATABASE IF NOT EXISTS logs;

                CREATE TABLE IF NOT EXISTS logs.log_events
                (
                    event_id UUID,
                    timestamp DateTime64(3, 'UTC'),
                    source LowCardinality(String),
                    severity LowCardinality(String),
                    vendor LowCardinality(String),
                    parser LowCardinality(String),
                    event_code String,
                    hostname String,
                    device_ip String,
                    message String,
                    correlation_device_id String,
                    correlation_device_name String,
                    correlation_region_name String,
                    correlation_datacenter_name String,
                    correlation_rack_name String,
                    correlation_ip_address String,
                    correlation_prefix String,
                    correlation_confidence Float64,
                    correlation_strategy String,
                    ai_category LowCardinality(String),
                    ai_summary String,
                    ai_recommended_action String,
                    ai_confidence Float64,
                    ai_model String,
                    tags_json String
                )
                ENGINE = MergeTree
                PARTITION BY toDate(timestamp)
                ORDER BY (source, timestamp, event_id)
                TTL timestamp + INTERVAL 180 DAY;

                CREATE TABLE IF NOT EXISTS logs.ingestion_batches
                (
                    batch_id UUID,
                    enqueued_at DateTime64(3, 'UTC'),
                    processed_at DateTime64(3, 'UTC'),
                    source LowCardinality(String),
                    received UInt32,
                    parsed UInt32,
                    stored UInt32,
                    dropped UInt32
                )
                ENGINE = MergeTree
                PARTITION BY toDate(enqueued_at)
                ORDER BY (source, enqueued_at, batch_id)
                TTL enqueued_at + INTERVAL 30 DAY;
                """,
                string.Empty,
                cancellationToken);

            var alterQueries = new[]
            {
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS vendor LowCardinality(String) DEFAULT 'Generic';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS parser LowCardinality(String) DEFAULT 'generic-line';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS event_code String DEFAULT 'N/A';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS hostname String DEFAULT '';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS device_ip String DEFAULT '';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS correlation_device_id String DEFAULT '';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS correlation_device_name String DEFAULT '';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS correlation_region_name String DEFAULT '';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS correlation_datacenter_name String DEFAULT '';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS correlation_rack_name String DEFAULT '';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS correlation_ip_address String DEFAULT '';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS correlation_prefix String DEFAULT '';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS correlation_confidence Float64 DEFAULT 0.0;",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS correlation_strategy String DEFAULT 'unmatched';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS ai_category LowCardinality(String) DEFAULT 'unknown';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS ai_summary String DEFAULT '';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS ai_recommended_action String DEFAULT '';",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS ai_confidence Float64 DEFAULT 0.5;",
                "ALTER TABLE logs.log_events ADD COLUMN IF NOT EXISTS ai_model String DEFAULT 'heuristic-v1';"
            };

            foreach (var alterQuery in alterQueries)
            {
                await ExecuteAsync(alterQuery, string.Empty, cancellationToken);
            }

            schemaReady = true;
        }
        finally
        {
            SchemaInitLock.Release();
        }
    }

    private async Task ExecuteAsync(string query, string body, CancellationToken cancellationToken)
    {
        var url = BuildUrl(query);
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        if (!string.IsNullOrWhiteSpace(body))
        {
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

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

    private static string EscapeSqlString(string value)
    {
        return value.Replace("\\", "\\\\", StringComparison.Ordinal).Replace("'", "''", StringComparison.Ordinal);
    }

    private static string GetString(JsonElement row, string field, string fallback)
    {
        if (!row.TryGetProperty(field, out var element))
        {
            return fallback;
        }

        return element.GetString() ?? fallback;
    }

    private static double GetDouble(JsonElement row, string field, double fallback)
    {
        if (!row.TryGetProperty(field, out var element))
        {
            return fallback;
        }

        return element.ValueKind switch
        {
            JsonValueKind.Number when element.TryGetDouble(out var number) => number,
            JsonValueKind.String when double.TryParse(element.GetString(), out var parsed) => parsed,
            _ => fallback
        };
    }

    private static string? NullIfEmpty(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private sealed record ClickHouseLogEventRow(
        [property: JsonPropertyName("event_id")] Guid EventId,
        [property: JsonPropertyName("timestamp")] string Timestamp,
        [property: JsonPropertyName("source")] string Source,
        [property: JsonPropertyName("severity")] string Severity,
        [property: JsonPropertyName("vendor")] string Vendor,
        [property: JsonPropertyName("parser")] string Parser,
        [property: JsonPropertyName("event_code")] string EventCode,
        [property: JsonPropertyName("hostname")] string Hostname,
        [property: JsonPropertyName("device_ip")] string DeviceIp,
        [property: JsonPropertyName("message")] string Message,
        [property: JsonPropertyName("correlation_device_id")] string CorrelationDeviceId,
        [property: JsonPropertyName("correlation_device_name")] string CorrelationDeviceName,
        [property: JsonPropertyName("correlation_region_name")] string CorrelationRegionName,
        [property: JsonPropertyName("correlation_datacenter_name")] string CorrelationDatacenterName,
        [property: JsonPropertyName("correlation_rack_name")] string CorrelationRackName,
        [property: JsonPropertyName("correlation_ip_address")] string CorrelationIpAddress,
        [property: JsonPropertyName("correlation_prefix")] string CorrelationPrefix,
        [property: JsonPropertyName("correlation_confidence")] double CorrelationConfidence,
        [property: JsonPropertyName("correlation_strategy")] string CorrelationStrategy,
        [property: JsonPropertyName("ai_category")] string AiCategory,
        [property: JsonPropertyName("ai_summary")] string AiSummary,
        [property: JsonPropertyName("ai_recommended_action")] string AiRecommendedAction,
        [property: JsonPropertyName("ai_confidence")] double AiConfidence,
        [property: JsonPropertyName("ai_model")] string AiModel,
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
