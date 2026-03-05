using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

namespace IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;

public interface ILogQueryService
{
    Task<IReadOnlyCollection<LogEventDto>> GetRecentAsync(int take, CancellationToken cancellationToken = default);
}
