using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

public sealed record LogEventDto(
    Guid Id,
    DateTimeOffset Timestamp,
    string Source,
    LogSeverity Severity,
    string Message,
    IReadOnlyDictionary<string, string> Tags);
