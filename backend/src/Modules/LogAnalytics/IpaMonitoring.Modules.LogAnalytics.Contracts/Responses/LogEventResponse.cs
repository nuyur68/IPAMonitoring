namespace IpaMonitoring.Modules.LogAnalytics.Contracts.Responses;

public sealed record LogEventResponse(
    Guid Id,
    DateTimeOffset Timestamp,
    string Source,
    string Severity,
    string Message,
    IReadOnlyDictionary<string, string> Tags);
