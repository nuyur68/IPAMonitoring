namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record BulkDeleteIpamResponse(
    string Resource,
    int DeletedCount);
