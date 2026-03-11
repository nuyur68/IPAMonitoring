using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

namespace IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;

public interface ILogCorrelationService
{
    Task<LogCorrelationDto> CorrelateAsync(
        string source,
        string message,
        string? hostname,
        string? sourceIp,
        IReadOnlyDictionary<string, string> tags,
        CancellationToken cancellationToken = default);
}
