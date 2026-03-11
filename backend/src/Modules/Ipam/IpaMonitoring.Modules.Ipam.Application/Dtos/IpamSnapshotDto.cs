namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record IpamSnapshotDto(
    IReadOnlyCollection<RegionDto> Regions,
    IReadOnlyCollection<DatacenterDto> Datacenters,
    IReadOnlyCollection<RackDto> Racks,
    IReadOnlyCollection<NetworkDeviceDto> Devices,
    IReadOnlyCollection<CableDto> Cables,
    IReadOnlyCollection<DeviceInterfaceDto> DeviceInterfaces,
    IReadOnlyCollection<PrefixDto> Prefixes,
    IReadOnlyCollection<IpAddressDto> IpAddresses,
    IReadOnlyCollection<VlanDto> Vlans,
    IReadOnlyCollection<VpnConnectionDto> VpnTunnels,
    IReadOnlyCollection<CorporateVpnDto> CorporateVpns,
    IReadOnlyCollection<VirtualMachineDto> VirtualMachines);
