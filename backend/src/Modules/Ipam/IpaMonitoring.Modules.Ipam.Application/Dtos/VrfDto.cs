namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record VrfDto(Guid Id, string Name, string RouteDistinguisher, string Description);
