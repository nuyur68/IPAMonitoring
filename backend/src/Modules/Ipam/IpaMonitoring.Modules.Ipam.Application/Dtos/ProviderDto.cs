namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record ProviderDto(
    Guid Id,
    string Name,
    string ServiceType,
    string ContactEmail,
    string Phone);
