namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record PrefixDto(
    Guid Id,
    string Cidr,
    Guid VrfId,
    string VrfName,
    Guid? VlanId,
    int? VlanNumber,
    string Site,
    string Tenant,
    string Status,
    int UsedAddresses,
    int FreeAddresses,
    int TotalAddresses,
    double UtilizationPercent);
