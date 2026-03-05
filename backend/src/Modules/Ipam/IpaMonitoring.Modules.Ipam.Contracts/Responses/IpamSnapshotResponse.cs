namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record IpamSnapshotResponse(
    IReadOnlyCollection<RegionResponse> Regions,
    IReadOnlyCollection<CableResponse> Cables,
    IReadOnlyCollection<RackResponse> Racks,
    IReadOnlyCollection<RentalServiceResponse> Rentals,
    IReadOnlyCollection<NetworkDeviceResponse> Devices,
    IReadOnlyCollection<DeviceInterfaceResponse> DeviceInterfaces,
    IReadOnlyCollection<DevicePowerFeedResponse> DevicePowerFeeds,
    IReadOnlyCollection<PrefixResponse> Prefixes,
    IReadOnlyCollection<IpAddressResponse> IpAddresses,
    IReadOnlyCollection<VpnConnectionResponse> VpnConnections,
    IReadOnlyCollection<WifiNetworkResponse> WifiNetworks,
    IReadOnlyCollection<VlanResponse> Vlans,
    IReadOnlyCollection<VrfResponse> Vrfs,
    IReadOnlyCollection<ProviderResponse> Providers,
    IReadOnlyCollection<VirtualMachineResponse> VirtualMachines,
    IReadOnlyCollection<NetworkSegmentResponse> Segments);
