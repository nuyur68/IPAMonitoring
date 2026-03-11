namespace IpaMonitoring.Modules.LogAnalytics.Contracts.Responses;

public sealed record MonitoringDeviceDetailsResponse(
    Guid DeviceId,
    string DeviceName,
    string Category,
    string Description,
    string RegionName,
    string DatacenterName,
    string? RackName,
    int InterfaceCount,
    string? SourceIp,
    string? ManagementIp,
    string Status,
    bool IsConnected,
    DateTimeOffset? LastLogAt,
    string? LastSeverity,
    IReadOnlyCollection<string> LogTypes,
    IReadOnlyCollection<MonitoringAiCategoryStatsResponse> AiCategoryStats);
