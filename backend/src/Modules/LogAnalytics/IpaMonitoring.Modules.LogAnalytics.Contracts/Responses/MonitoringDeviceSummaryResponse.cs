namespace IpaMonitoring.Modules.LogAnalytics.Contracts.Responses;

public sealed record MonitoringDeviceSummaryResponse(
    Guid DeviceId,
    string DeviceName,
    string RegionName,
    string DatacenterName,
    string? RackName,
    string? SourceIp,
    string? ManagementIp,
    string Status,
    bool IsConnected,
    bool MonitoringEnabled,
    bool SnmpEnabled,
    bool SnmpConnected,
    bool HasProblems,
    DateTimeOffset? LastLogAt,
    string? LastSeverity,
    IReadOnlyCollection<string> LogTypes);
