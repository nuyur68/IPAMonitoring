namespace IpaMonitoring.Modules.LogAnalytics.Domain.Entities;

public sealed record LogCorrelationInfo(
    string? DeviceId,
    string? DeviceName,
    string? RegionName,
    string? DatacenterName,
    string? RackName,
    string? IpAddress,
    string? Prefix,
    double Confidence,
    string Strategy);
