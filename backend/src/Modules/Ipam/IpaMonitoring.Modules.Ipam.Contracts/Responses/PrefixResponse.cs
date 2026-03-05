namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record PrefixResponse(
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
