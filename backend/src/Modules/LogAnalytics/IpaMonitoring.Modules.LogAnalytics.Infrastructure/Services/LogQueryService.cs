using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;
using IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;
using IpaMonitoring.Modules.LogAnalytics.Infrastructure.Storage;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Services;

public sealed class LogQueryService(ClickHouseLogsClient clickHouseLogsClient) : ILogQueryService
{
    public Task<IReadOnlyCollection<LogEventDto>> GetRecentAsync(
        int take,
        string? query = null,
        string? deviceId = null,
        CancellationToken cancellationToken = default)
    {
        var safeTake = Math.Clamp(take, 1, 5_000);
        return clickHouseLogsClient.GetRecentAsync(safeTake, query, deviceId, cancellationToken);
    }

    public Task<LogEventDto?> GetByIdAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        return clickHouseLogsClient.GetByIdAsync(eventId, cancellationToken);
    }
}
