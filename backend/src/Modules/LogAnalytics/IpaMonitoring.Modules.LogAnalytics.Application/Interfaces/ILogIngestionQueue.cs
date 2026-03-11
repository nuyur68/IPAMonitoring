using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

namespace IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;

public interface ILogIngestionQueue
{
    ValueTask<Guid> EnqueueAsync(
        string source,
        IReadOnlyCollection<string> lines,
        LogIngestContextDto? context = null,
        CancellationToken cancellationToken = default);

    IAsyncEnumerable<QueuedLogBatchDto> DequeueAllAsync(CancellationToken cancellationToken = default);
}
