namespace IpaMonitoring.Modules.LogAnalytics.Contracts.Responses;

public sealed record LogCorrelationResponse(
    string? DeviceId,
    string? DeviceName,
    string? RegionName,
    string? DatacenterName,
    string? RackName,
    string? IpAddress,
    string? Prefix,
    double Confidence,
    string Strategy);
