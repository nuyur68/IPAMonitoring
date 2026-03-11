using IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.HostedServices;

public sealed class QueuedLogIngestionBackgroundService(
    ILogger<QueuedLogIngestionBackgroundService> logger,
    ILogIngestionQueue queue,
    ILogIngestionService ingestionService) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Queued log ingestion consumer started");

        await foreach (var batch in queue.DequeueAllAsync(stoppingToken))
        {
            if (batch.Lines.Count == 0)
            {
                logger.LogWarning("Log batch {BatchId} skipped because it has no lines", batch.BatchId);
                continue;
            }

            var result = await ingestionService.IngestAsync(
                batch.Source,
                batch.Lines,
                batch.Context,
                batch.BatchId,
                batch.EnqueuedAt,
                stoppingToken);

            logger.LogInformation(
                "Log batch processed: batchId={BatchId}, source={Source}, received={Received}, parsed={Parsed}, stored={Stored}, dropped={Dropped}",
                batch.BatchId,
                batch.Source,
                result.Received,
                result.Parsed,
                result.Stored,
                result.Dropped);
        }
    }
}
