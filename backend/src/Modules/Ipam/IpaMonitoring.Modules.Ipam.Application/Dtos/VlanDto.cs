namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record VlanDto(
    Guid Id,
    int Number,
    string Name,
    string Site,
    Guid? VrfId,
    string? VrfName,
    string Description);
