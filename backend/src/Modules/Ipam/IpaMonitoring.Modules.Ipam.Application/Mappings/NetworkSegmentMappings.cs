using IpaMonitoring.Modules.Ipam.Application.Dtos;
using IpaMonitoring.Modules.Ipam.Domain.Entities;

namespace IpaMonitoring.Modules.Ipam.Application.Mappings;

public static class NetworkSegmentMappings
{
    public static NetworkSegmentDto ToDto(this NetworkSegment segment)
    {
        return new NetworkSegmentDto(
            segment.Id,
            segment.Cidr,
            segment.Vrf,
            segment.Site,
            segment.Tenant,
            segment.UsedAddresses,
            segment.FreeAddresses,
            segment.TotalAddresses,
            segment.UtilizationPercent);
    }
}
