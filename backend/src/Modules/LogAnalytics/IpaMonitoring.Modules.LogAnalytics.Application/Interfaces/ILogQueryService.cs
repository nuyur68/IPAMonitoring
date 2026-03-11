using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

namespace IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;

public interface ILogQueryService
{
    Task<IReadOnlyCollection<LogEventDto>> GetRecentAsync(
        int take,
        string? query = null,
        string? deviceId = null,
        CancellationToken cancellationToken = default);

    Task<LogEventDto?> GetByIdAsync(Guid eventId, CancellationToken cancellationToken = default);
}
