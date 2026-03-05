using IpaMonitoring.Modules.Ipam.Application.Dtos;

namespace IpaMonitoring.Modules.Ipam.Application.Interfaces;

public interface IIpamReadService
{
    Task<IpamSnapshotDto> GetSnapshotAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<RegionDto>> GetRegionsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CableDto>> GetCablesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<RackDto>> GetRacksAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<RentalServiceDto>> GetRentalsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<NetworkDeviceDto>> GetDevicesAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<DeviceInterfaceDto>> GetDeviceInterfacesAsync(Guid? deviceId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<DevicePowerFeedDto>> GetDevicePowerFeedsAsync(Guid? deviceId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<NetworkSegmentDto>> GetSegmentsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<VrfDto>> GetVrfsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<VlanDto>> GetVlansAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<PrefixDto>> GetPrefixesAsync(Guid? vrfId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<IpAddressDto>> GetIpAddressesAsync(Guid? prefixId, Guid? vrfId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<VpnConnectionDto>> GetVpnConnectionsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<WifiNetworkDto>> GetWifiNetworksAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ProviderDto>> GetProvidersAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<VirtualMachineDto>> GetVirtualMachinesAsync(CancellationToken cancellationToken = default);
}
