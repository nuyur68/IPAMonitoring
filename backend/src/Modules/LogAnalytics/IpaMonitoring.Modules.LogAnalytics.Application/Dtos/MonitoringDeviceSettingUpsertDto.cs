namespace IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

public sealed record MonitoringDeviceSettingUpsertDto(
    bool MonitoringEnabled,
    bool SnmpEnabled,
    string SnmpVersion,
    string? SnmpHost,
    int? SnmpPort,
    string? SnmpCommunity);
