namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record IpamSnapshotResponse(
    IReadOnlyCollection<RegionResponse> Regions,
    IReadOnlyCollection<DatacenterResponse> Datacenters,
    IReadOnlyCollection<RackResponse> Racks,
    IReadOnlyCollection<NetworkDeviceResponse> Devices,
    IReadOnlyCollection<CableResponse> Cables,
    IReadOnlyCollection<DeviceInterfaceResponse> DeviceInterfaces,
    IReadOnlyCollection<PrefixResponse> Prefixes,
    IReadOnlyCollection<IpAddressResponse> IpAddresses,
    IReadOnlyCollection<VlanResponse> Vlans,
    IReadOnlyCollection<VpnConnectionResponse> VpnTunnels,
    IReadOnlyCollection<CorporateVpnResponse> CorporateVpns,
    IReadOnlyCollection<VirtualMachineResponse> VirtualMachines);
