namespace IpaMonitoring.Modules.LogAnalytics.Contracts.Requests;

public sealed record IngestLogsRequest(
    string Source,
    IReadOnlyCollection<string> Lines,
    string? SourceIp,
    string? Hostname,
    string? VendorHint,
    string? DeviceHint,
    IReadOnlyDictionary<string, string>? Metadata);
