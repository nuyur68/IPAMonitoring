namespace IpaMonitoring.Modules.LogAnalytics.Contracts.Responses;

public sealed record MonitoringDeviceSettingsResponse(
    Guid DeviceId,
    bool MonitoringEnabled,
    bool SnmpEnabled,
    string SnmpVersion,
    string? SnmpHost,
    int SnmpPort,
    string? SnmpCommunity,
    DateTimeOffset UpdatedAt);
