using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

namespace IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;

public interface ILogIngestionService
{
    Task<IngestionResultDto> IngestAsync(
        string source,
        IReadOnlyCollection<string> lines,
        Guid? batchId = null,
        DateTimeOffset? enqueuedAt = null,
        CancellationToken cancellationToken = default);
}
