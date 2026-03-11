using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

public sealed record LogEventDto(
    Guid Id,
    DateTimeOffset Timestamp,
    string Source,
    LogSeverity Severity,
    string Vendor,
    string Parser,
    string EventCode,
    string? Hostname,
    string? DeviceIp,
    string Message,
    LogCorrelationDto Correlation,
    LogAiInsightDto AiInsight,
    IReadOnlyDictionary<string, string> Tags);
