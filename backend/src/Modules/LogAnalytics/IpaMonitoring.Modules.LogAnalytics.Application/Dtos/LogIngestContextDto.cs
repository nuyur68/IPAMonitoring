namespace IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

public sealed record LogIngestContextDto(
    string? SourceIp = null,
    string? Hostname = null,
    string? VendorHint = null,
    string? DeviceHint = null,
    IReadOnlyDictionary<string, string>? Metadata = null);
