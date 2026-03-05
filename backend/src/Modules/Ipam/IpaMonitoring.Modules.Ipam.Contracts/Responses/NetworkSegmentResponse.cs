namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record NetworkSegmentResponse(
    Guid Id,
    string Cidr,
    string Vrf,
    string Site,
    string Tenant,
    int UsedAddresses,
    int FreeAddresses,
    int TotalAddresses,
    double UtilizationPercent);
