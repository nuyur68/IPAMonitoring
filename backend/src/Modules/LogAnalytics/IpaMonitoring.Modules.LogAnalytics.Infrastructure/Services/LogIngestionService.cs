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
    ILogCorrelationService correlationService,
    ILogAiAnalyzer aiAnalyzer,
    ILogLearningService learningService,
    IDistributedCache distributedCache,
    ILogger<LogIngestionService> logger) : ILogIngestionService
{
    public async Task<IngestionResultDto> IngestAsync(
        string source,
        IReadOnlyCollection<string> lines,
        LogIngestContextDto? context = null,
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

            var parsed = RawLogParser.Parse(
                normalizedSource,
                line,
                dateTimeProvider.UtcNow,
                context?.VendorHint);

            var tags = new Dictionary<string, string>(parsed.Tags, StringComparer.OrdinalIgnoreCase);
            if (context?.Metadata is not null)
            {
                foreach (var (key, value) in context.Metadata)
                {
                    if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(value))
                    {
                        continue;
                    }

                    tags[key.Trim()] = value.Trim();
                }
            }

            var effectiveHostname = parsed.Hostname ?? context?.Hostname ?? context?.DeviceHint;
            var effectiveSourceIp = parsed.DeviceIp ?? context?.SourceIp;

            var learnedPattern = await learningService.TryMatchAsync(
                parsed.Message,
                parsed.Vendor,
                parsed.Parser,
                cancellationToken);

            var aiInsight = learnedPattern is not null
                ? new LogAiInsight(
                    learnedPattern.Category,
                    learnedPattern.Summary,
                    "Применен обученный шаблон. Подтвердите корректность и обновите правила при необходимости.",
                    Math.Clamp(learnedPattern.Confidence, 0.1, 1.0),
                    $"learned-pattern:{learnedPattern.HitCount}")
                : ToDomainInsight(await aiAnalyzer.AnalyzeAsync(
                    new LogAiAnalyzeInputDto(
                        normalizedSource,
                        parsed.Message,
                        parsed.Severity,
                        parsed.Vendor,
                        parsed.Parser,
                        parsed.EventCode,
                        effectiveHostname,
                        effectiveSourceIp,
                        tags),
                    cancellationToken));

            var correlation = await correlationService.CorrelateAsync(
                normalizedSource,
                parsed.Message,
                effectiveHostname,
                effectiveSourceIp,
                tags,
                cancellationToken);

            parsedEvents.Add(new LogEvent(
                Guid.NewGuid(),
                parsed.Timestamp,
                normalizedSource,
                parsed.Severity,
                parsed.Vendor,
                parsed.Parser,
                parsed.EventCode,
                effectiveHostname,
                effectiveSourceIp,
                parsed.Message,
                new LogCorrelationInfo(
                    correlation.DeviceId,
                    correlation.DeviceName,
                    correlation.RegionName,
                    correlation.DatacenterName,
                    correlation.RackName,
                    correlation.IpAddress,
                    correlation.Prefix,
                    correlation.Confidence,
                    correlation.Strategy),
                aiInsight,
                tags));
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

    private static LogAiInsight ToDomainInsight(LogAiInsightDto insight)
    {
        return new LogAiInsight(
            insight.Category,
            insight.Summary,
            insight.RecommendedAction,
            insight.Confidence,
            insight.Model);
    }
}
