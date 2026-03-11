namespace IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

public sealed record LogCorrelationDto(
    string? DeviceId,
    string? DeviceName,
    string? RegionName,
    string? DatacenterName,
    string? RackName,
    string? IpAddress,
    string? Prefix,
    double Confidence,
    string Strategy);
