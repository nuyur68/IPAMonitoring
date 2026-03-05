using System.Text.Json;
using IpaMonitoring.BuildingBlocks.Application.Abstractions;
using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;
using IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;
using IpaMonitoring.Modules.LogAnalytics.Domain.Entities;
using IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;
using IpaMonitoring.Modules.LogAnalytics.Infrastructure.Storage;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Services;

public sealed class LogIngestionService(
    IDateTimeProvider dateTimeProvider,
    ClickHouseLogsClient clickHouseLogsClient,
    IDistributedCache distributedCache,
    ILogger<LogIngestionService> logger) : ILogIngestionService
{
    public async Task<IngestionResultDto> IngestAsync(
        string source,
        IReadOnlyCollection<string> lines,
        Guid? batchId = null,
        DateTimeOffset? enqueuedAt = null,
        CancellationToken cancellationToken = default)
    {
        if (lines.Count == 0)
        {
            return new IngestionResultDto(0, 0, 0, 0);
        }

        var normalizedSource = string.IsNullOrWhiteSpace(source) ? "unknown" : source.Trim();
        var parsedEvents = new List<LogEvent>(lines.Count);

        foreach (var line in lines)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            parsedEvents.Add(RawLogParser.Parse(normalizedSource, line, dateTimeProvider.UtcNow));
        }

        var stored = await clickHouseLogsClient.InsertEventsAsync(parsedEvents, cancellationToken);
        var dropped = lines.Count - parsedEvents.Count;

        var effectiveBatchId = batchId ?? Guid.NewGuid();
        var effectiveEnqueuedAt = enqueuedAt ?? dateTimeProvider.UtcNow;
        var processedAt = dateTimeProvider.UtcNow;

        await clickHouseLogsClient.InsertBatchAsync(
            effectiveBatchId,
            effectiveEnqueuedAt,
            processedAt,
            normalizedSource,
            lines.Count,
            parsedEvents.Count,
            stored,
            dropped,
            cancellationToken);

        try
        {
            var cachePayload = JsonSerializer.Serialize(new
            {
                BatchId = effectiveBatchId,
                Source = normalizedSource,
                Received = lines.Count,
                Parsed = parsedEvents.Count,
                Stored = stored,
                Dropped = dropped,
                ProcessedAt = processedAt
            });

            await distributedCache.SetStringAsync(
                $"logs:last-batch:{normalizedSource}",
                cachePayload,
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
                },
                cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Failed to cache last log ingestion batch for source {Source}", normalizedSource);
        }

        return new IngestionResultDto(lines.Count, parsedEvents.Count, stored, dropped);
    }
}
