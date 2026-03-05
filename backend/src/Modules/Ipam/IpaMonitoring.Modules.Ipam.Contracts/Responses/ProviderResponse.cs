namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record ProviderResponse(
    Guid Id,
    string Name,
    string ServiceType,
    string ContactEmail,
    string Phone);
