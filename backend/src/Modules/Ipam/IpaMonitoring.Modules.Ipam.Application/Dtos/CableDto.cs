namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record CableDto(
    Guid Id,
    string Label,
    string SourceDevice,
    string SourcePort,
    string TargetDevice,
    string TargetPort,
    string Medium,
    decimal LengthMeters,
    string Status);
