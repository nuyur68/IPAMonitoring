namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record CableResponse(
    Guid Id,
    string Label,
    string SourceDevice,
    string SourcePort,
    string TargetDevice,
    string TargetPort,
    string Medium,
    decimal LengthMeters,
    string Status);
