namespace IpaMonitoring.Modules.Ipam.Contracts.Requests;

public sealed record BulkDeleteIpamRequest(
    string Resource,
    IReadOnlyCollection<Guid> Ids);
