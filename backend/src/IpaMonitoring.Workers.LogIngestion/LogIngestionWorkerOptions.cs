namespace IpaMonitoring.Workers.LogIngestion;

public sealed class LogIngestionWorkerOptions
{
    public const string SectionName = "LogIngestionWorker";

    public string SourceName { get; init; } = "edge-firewall-1";

    public int BatchSize { get; init; } = 20;

    public int IntervalSeconds { get; init; } = 5;
}
