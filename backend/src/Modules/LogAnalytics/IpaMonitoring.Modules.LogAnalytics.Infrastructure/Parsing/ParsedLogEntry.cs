using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal sealed record ParsedLogEntry(
    DateTimeOffset Timestamp,
    LogSeverity Severity,
    string Vendor,
    string Parser,
    string EventCode,
    string Message,
    string? Hostname,
    string? DeviceIp,
    IReadOnlyDictionary<string, string> Tags);
