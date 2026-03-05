namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record IpamSnapshotDto(
    IReadOnlyCollection<RegionDto> Regions,
    IReadOnlyCollection<CableDto> Cables,
    IReadOnlyCollection<RackDto> Racks,
    IReadOnlyCollection<RentalServiceDto> Rentals,
    IReadOnlyCollection<NetworkDeviceDto> Devices,
    IReadOnlyCollection<DeviceInterfaceDto> DeviceInterfaces,
    IReadOnlyCollection<DevicePowerFeedDto> DevicePowerFeeds,
    IReadOnlyCollection<PrefixDto> Prefixes,
    IReadOnlyCollection<IpAddressDto> IpAddresses,
    IReadOnlyCollection<VpnConnectionDto> VpnConnections,
    IReadOnlyCollection<WifiNetworkDto> WifiNetworks,
    IReadOnlyCollection<VlanDto> Vlans,
    IReadOnlyCollection<VrfDto> Vrfs,
    IReadOnlyCollection<ProviderDto> Providers,
    IReadOnlyCollection<VirtualMachineDto> VirtualMachines,
    IReadOnlyCollection<NetworkSegmentDto> Segments);
