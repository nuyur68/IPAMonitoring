namespace IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

public sealed record MonitoringDeviceSettingDto(
    Guid DeviceId,
    bool MonitoringEnabled,
    bool SnmpEnabled,
    string SnmpVersion,
    string? SnmpHost,
    int SnmpPort,
    string? SnmpCommunity,
    DateTimeOffset UpdatedAt);
