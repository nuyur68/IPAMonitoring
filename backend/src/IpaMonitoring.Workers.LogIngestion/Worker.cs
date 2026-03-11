using IpaMonitoring.BuildingBlocks.Application.Abstractions;
using IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IpaMonitoring.Workers.LogIngestion;

public sealed class Worker(
    ILogger<Worker> logger,
    IDateTimeProvider dateTimeProvider,
    ILogIngestionQueue ingestionQueue,
    IOptionsMonitor<LogIngestionWorkerOptions> optionsMonitor) : BackgroundService
{
    private readonly SyntheticLogBatchFactory batchFactory = new();

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Log ingestion producer worker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            var options = optionsMonitor.CurrentValue;
            var safeBatchSize = Math.Max(1, options.BatchSize);
            var safeInterval = Math.Max(1, options.IntervalSeconds);

            var lines = batchFactory.CreateBatch(safeBatchSize, dateTimeProvider.UtcNow);
            var batchId = await ingestionQueue.EnqueueAsync(
                options.SourceName,
                lines,
                context: null,
                cancellationToken: stoppingToken);

            logger.LogInformation(
                "Worker batch queued: batchId={BatchId}, source={Source}, lines={LineCount}",
                batchId,
                options.SourceName,
                lines.Count);

            await Task.Delay(TimeSpan.FromSeconds(safeInterval), stoppingToken);
        }
    }
}
