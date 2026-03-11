namespace IpaMonitoring.Modules.LogAnalytics.Contracts.Responses;

public sealed record LogEventResponse(
    Guid Id,
    DateTimeOffset Timestamp,
    string Source,
    string Severity,
    string Vendor,
    string Parser,
    string EventCode,
    string? Hostname,
    string? DeviceIp,
    string Message,
    LogCorrelationResponse Correlation,
    LogAiInsightResponse AiInsight,
    IReadOnlyDictionary<string, string> Tags);
