namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record NetworkSegmentDto(
    Guid Id,
    string Cidr,
    string Vrf,
    string Site,
    string Tenant,
    int UsedAddresses,
    int FreeAddresses,
    int TotalAddresses,
    double UtilizationPercent);
