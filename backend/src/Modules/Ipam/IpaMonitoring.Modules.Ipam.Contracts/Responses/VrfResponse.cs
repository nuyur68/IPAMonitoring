namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record VrfResponse(Guid Id, string Name, string RouteDistinguisher, string Description);
