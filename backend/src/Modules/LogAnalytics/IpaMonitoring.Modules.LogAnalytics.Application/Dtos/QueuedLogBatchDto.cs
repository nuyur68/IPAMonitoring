namespace IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

public sealed record QueuedLogBatchDto(
    Guid BatchId,
    string Source,
    IReadOnlyCollection<string> Lines,
    LogIngestContextDto? Context,
    DateTimeOffset EnqueuedAt);
