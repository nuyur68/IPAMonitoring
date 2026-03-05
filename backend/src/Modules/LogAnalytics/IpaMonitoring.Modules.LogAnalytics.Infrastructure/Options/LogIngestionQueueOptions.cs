namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Options;

public sealed class LogIngestionQueueOptions
{
    public const string SectionName = "LogAnalytics:Queue";

    public int Capacity { get; init; } = 10_000;

    public string QueueName { get; init; } = "ipamonitoring.logs.ingestion";

    public ushort ConsumerPrefetchCount { get; init; } = 100;
}
