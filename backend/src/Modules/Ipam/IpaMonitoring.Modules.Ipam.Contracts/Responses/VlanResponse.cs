namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record VlanResponse(
    Guid Id,
    int Number,
    string Name,
    string Site,
    Guid? VrfId,
    string? VrfName,
    string Description);
