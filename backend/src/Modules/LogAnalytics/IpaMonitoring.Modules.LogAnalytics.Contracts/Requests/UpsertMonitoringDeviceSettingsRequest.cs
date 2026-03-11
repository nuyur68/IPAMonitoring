namespace IpaMonitoring.Modules.LogAnalytics.Contracts.Requests;

public sealed record UpsertMonitoringDeviceSettingsRequest(
    bool MonitoringEnabled,
    bool SnmpEnabled,
    string SnmpVersion,
    string? SnmpHost,
    int? SnmpPort,
    string? SnmpCommunity);
