namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record UpsertIpamEntityResponse(
    string Resource,
    Guid? EntityId,
    bool Success,
    string Message);
