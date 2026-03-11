using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

public sealed record LogAiAnalyzeInputDto(
    string Source,
    string Message,
    LogSeverity Severity,
    string Vendor,
    string Parser,
    string EventCode,
    string? Hostname,
    string? DeviceIp,
    IReadOnlyDictionary<string, string> Tags);
