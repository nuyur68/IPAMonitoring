using System.Text.Json;
using Dapper;
using IpaMonitoring.Modules.Ipam.Application.Dtos;
using IpaMonitoring.Modules.Ipam.Application.Interfaces;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace IpaMonitoring.Modules.Ipam.Infrastructure.Services;

public sealed class PostgresIpamReadService(
    NpgsqlDataSource dataSource,
    IDistributedCache distributedCache,
    ILogger<PostgresIpamReadService> logger) : IIpamReadService
{
    private static readonly JsonSerializerOptions CacheJsonOptions = new(JsonSerializerDefaults.Web);

    public Task<IpamSnapshotDto> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        return GetOrSetCacheAsync(
            "ipam:snapshot:v1",
            async () =>
            {
                var regions = await GetRegionsAsync(cancellationToken);
                var cables = await GetCablesAsync(cancellationToken);
                var racks = await GetRacksAsync(cancellationToken);
                var rentals = await GetRentalsAsync(cancellationToken);
                var devices = await GetDevicesAsync(cancellationToken);
                var deviceInterfaces = await GetDeviceInterfacesAsync(deviceId: null, cancellationToken);
                var devicePowerFeeds = await GetDevicePowerFeedsAsync(deviceId: null, cancellationToken);
                var prefixes = await GetPrefixesAsync(vrfId: null, cancellationToken);
                var ipAddresses = await GetIpAddressesAsync(prefixId: null, vrfId: null, cancellationToken);
                var vpnConnections = await GetVpnConnectionsAsync(cancellationToken);
                var wifiNetworks = await GetWifiNetworksAsync(cancellationToken);
                var vlans = await GetVlansAsync(cancellationToken);
                var vrfs = await GetVrfsAsync(cancellationToken);
                var providers = await GetProvidersAsync(cancellationToken);
                var virtualMachines = await GetVirtualMachinesAsync(cancellationToken);
                var segments = await GetSegmentsAsync(cancellationToken);

                return new IpamSnapshotDto(
                    regions,
                    cables,
                    racks,
                    rentals,
                    devices,
                    deviceInterfaces,
                    devicePowerFeeds,
                    prefixes,
                    ipAddresses,
                    vpnConnections,
                    wifiNetworks,
                    vlans,
                    vrfs,
                    providers,
                    virtualMachines,
                    segments);
            },
            cancellationToken);
    }

    public Task<IReadOnlyCollection<RegionDto>> GetRegionsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                r.id AS \"Id\",
                r.name AS \"Name\",
                r.code AS \"Code\",
                r.country AS \"Country\",
                r.city AS \"City\",
                r.address AS \"Address\",
                r.parent_region_id AS \"ParentRegionId\",
                parent.name AS \"ParentRegionName\"
            FROM ipam.regions r
            LEFT JOIN ipam.regions parent ON parent.id = r.parent_region_id
            ORDER BY r.name;
            """;

        return GetOrSetCacheAsync("ipam:regions:v1", () => QueryAsync<RegionDto>(sql, null, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyCollection<CableDto>> GetCablesAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                c.id AS \"Id\",
                c.label AS \"Label\",
                c.source_device AS \"SourceDevice\",
                c.source_port AS \"SourcePort\",
                c.target_device AS \"TargetDevice\",
                c.target_port AS \"TargetPort\",
                c.medium AS \"Medium\",
                c.length_meters AS \"LengthMeters\",
                c.status AS \"Status\"
            FROM ipam.cables c
            ORDER BY c.label;
            """;

        return GetOrSetCacheAsync("ipam:cables:v1", () => QueryAsync<CableDto>(sql, null, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyCollection<RackDto>> GetRacksAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                r.id AS \"Id\",
                r.name AS \"Name\",
                r.region_id AS \"RegionId\",
                region.name AS \"RegionName\",
                r.row_code AS \"Row\",
                r.capacity_units AS \"CapacityUnits\",
                r.occupied_units AS \"OccupiedUnits\",
                (r.capacity_units - r.occupied_units) AS \"FreeUnits\"
            FROM ipam.racks r
            INNER JOIN ipam.regions region ON region.id = r.region_id
            ORDER BY region.name, r.name;
            """;

        return GetOrSetCacheAsync("ipam:racks:v1", () => QueryAsync<RackDto>(sql, null, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyCollection<RentalServiceDto>> GetRentalsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                r.id AS \"Id\",
                r.service_name AS \"ServiceName\",
                r.provider_id AS \"ProviderId\",
                p.name AS \"ProviderName\",
                r.region_id AS \"RegionId\",
                region.name AS \"RegionName\",
                r.contract_number AS \"ContractNumber\",
                r.monthly_cost AS \"MonthlyCost\",
                r.currency AS \"Currency\",
                r.contract_due_date AS \"ContractDueDate\"
            FROM ipam.rental_services r
            INNER JOIN ipam.providers p ON p.id = r.provider_id
            INNER JOIN ipam.regions region ON region.id = r.region_id
            ORDER BY r.service_name;
            """;

        return GetOrSetCacheAsync("ipam:rentals:v1", () => QueryAsync<RentalServiceDto>(sql, null, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyCollection<NetworkDeviceDto>> GetDevicesAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                d.id AS \"Id\",
                d.name AS \"Name\",
                d.category AS \"Category\",
                d.vendor AS \"Vendor\",
                d.model AS \"Model\",
                d.region_id AS \"RegionId\",
                region.name AS \"RegionName\",
                d.rack_id AS \"RackId\",
                rack.name AS \"RackName\",
                d.management_ip AS \"ManagementIp\",
                d.status AS \"Status\"
            FROM ipam.network_devices d
            INNER JOIN ipam.regions region ON region.id = d.region_id
            LEFT JOIN ipam.racks rack ON rack.id = d.rack_id
            ORDER BY d.category, d.name;
            """;

        return GetOrSetCacheAsync("ipam:devices:v1", () => QueryAsync<NetworkDeviceDto>(sql, null, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyCollection<DeviceInterfaceDto>> GetDeviceInterfacesAsync(Guid? deviceId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                i.id AS \"Id\",
                i.device_id AS \"DeviceId\",
                d.name AS \"DeviceName\",
                i.name AS \"Name\",
                i.interface_type AS \"InterfaceType\",
                i.speed_mbps AS \"SpeedMbps\",
                i.is_up AS \"IsUp\",
                COALESCE(i.connected_to, '') AS \"ConnectedTo\"
            FROM ipam.device_interfaces i
            INNER JOIN ipam.network_devices d ON d.id = i.device_id
            WHERE (@DeviceId IS NULL OR i.device_id = @DeviceId)
            ORDER BY d.name, i.name;
            """;

        var cacheKey = $"ipam:interfaces:v1:{deviceId?.ToString() ?? "all"}";
        var parameters = new { DeviceId = deviceId };

        return GetOrSetCacheAsync(cacheKey, () => QueryAsync<DeviceInterfaceDto>(sql, parameters, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyCollection<DevicePowerFeedDto>> GetDevicePowerFeedsAsync(Guid? deviceId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                p.id AS \"Id\",
                p.device_id AS \"DeviceId\",
                d.name AS \"DeviceName\",
                p.feed_name AS \"FeedName\",
                p.source AS \"Source\",
                p.voltage AS \"Voltage\",
                p.power_watts AS \"PowerWatts\",
                p.is_redundant AS \"IsRedundant\"
            FROM ipam.device_power_feeds p
            INNER JOIN ipam.network_devices d ON d.id = p.device_id
            WHERE (@DeviceId IS NULL OR p.device_id = @DeviceId)
            ORDER BY d.name, p.feed_name;
            """;

        var cacheKey = $"ipam:power:v1:{deviceId?.ToString() ?? "all"}";
        var parameters = new { DeviceId = deviceId };

        return GetOrSetCacheAsync(cacheKey, () => QueryAsync<DevicePowerFeedDto>(sql, parameters, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyCollection<NetworkSegmentDto>> GetSegmentsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                p.id AS \"Id\",
                p.cidr AS \"Cidr\",
                v.name AS \"Vrf\",
                p.site AS \"Site\",
                p.tenant AS \"Tenant\",
                p.used_addresses AS \"UsedAddresses\",
                (p.total_addresses - p.used_addresses) AS \"FreeAddresses\",
                p.total_addresses AS \"TotalAddresses\",
                ROUND((p.used_addresses::numeric / NULLIF(p.total_addresses, 0)) * 100, 2) AS \"UtilizationPercent\"
            FROM ipam.prefixes p
            INNER JOIN ipam.vrfs v ON v.id = p.vrf_id
            ORDER BY \"UtilizationPercent\" DESC;
            """;

        return GetOrSetCacheAsync("ipam:segments:v1", () => QueryAsync<NetworkSegmentDto>(sql, null, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyCollection<VrfDto>> GetVrfsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                v.id AS \"Id\",
                v.name AS \"Name\",
                v.route_distinguisher AS \"RouteDistinguisher\",
                COALESCE(v.description, '') AS \"Description\"
            FROM ipam.vrfs v
            ORDER BY v.name;
            """;

        return GetOrSetCacheAsync("ipam:vrfs:v1", () => QueryAsync<VrfDto>(sql, null, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyCollection<VlanDto>> GetVlansAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                v.id AS \"Id\",
                v.number AS \"Number\",
                v.name AS \"Name\",
                v.site AS \"Site\",
                v.vrf_id AS \"VrfId\",
                vrf.name AS \"VrfName\",
                COALESCE(v.description, '') AS \"Description\"
            FROM ipam.vlans v
            LEFT JOIN ipam.vrfs vrf ON vrf.id = v.vrf_id
            ORDER BY v.site, v.number;
            """;

        return GetOrSetCacheAsync("ipam:vlans:v1", () => QueryAsync<VlanDto>(sql, null, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyCollection<PrefixDto>> GetPrefixesAsync(Guid? vrfId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                p.id AS \"Id\",
                p.cidr AS \"Cidr\",
                p.vrf_id AS \"VrfId\",
                vrf.name AS \"VrfName\",
                p.vlan_id AS \"VlanId\",
                vlan.number AS \"VlanNumber\",
                p.site AS \"Site\",
                p.tenant AS \"Tenant\",
                p.status AS \"Status\",
                p.used_addresses AS \"UsedAddresses\",
                (p.total_addresses - p.used_addresses) AS \"FreeAddresses\",
                p.total_addresses AS \"TotalAddresses\",
                ROUND((p.used_addresses::numeric / NULLIF(p.total_addresses, 0)) * 100, 2) AS \"UtilizationPercent\"
            FROM ipam.prefixes p
            INNER JOIN ipam.vrfs vrf ON vrf.id = p.vrf_id
            LEFT JOIN ipam.vlans vlan ON vlan.id = p.vlan_id
            WHERE (@VrfId IS NULL OR p.vrf_id = @VrfId)
            ORDER BY p.cidr;
            """;

        var parameters = new { VrfId = vrfId };
        var cacheKey = $"ipam:prefixes:v1:{vrfId?.ToString() ?? "all"}";

        return GetOrSetCacheAsync(cacheKey, () => QueryAsync<PrefixDto>(sql, parameters, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyCollection<IpAddressDto>> GetIpAddressesAsync(Guid? prefixId, Guid? vrfId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                i.id AS \"Id\",
                i.address AS \"Address\",
                i.prefix_id AS \"PrefixId\",
                p.cidr AS \"PrefixCidr\",
                i.vrf_id AS \"VrfId\",
                vrf.name AS \"VrfName\",
                i.role AS \"Role\",
                i.status AS \"Status\",
                COALESCE(i.dns_name, '') AS \"DnsName\",
                COALESCE(i.description, '') AS \"Description\"
            FROM ipam.ip_addresses i
            INNER JOIN ipam.prefixes p ON p.id = i.prefix_id
            INNER JOIN ipam.vrfs vrf ON vrf.id = i.vrf_id
            WHERE (@PrefixId IS NULL OR i.prefix_id = @PrefixId)
              AND (@VrfId IS NULL OR i.vrf_id = @VrfId)
            ORDER BY i.address;
            """;

        var parameters = new { PrefixId = prefixId, VrfId = vrfId };
        var cacheKey = $"ipam:ips:v1:{prefixId?.ToString() ?? "all"}:{vrfId?.ToString() ?? "all"}";

        return GetOrSetCacheAsync(cacheKey, () => QueryAsync<IpAddressDto>(sql, parameters, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyCollection<VpnConnectionDto>> GetVpnConnectionsAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                v.id AS \"Id\",
                v.name AS \"Name\",
                v.vpn_type AS \"VpnType\",
                v.local_endpoint AS \"LocalEndpoint\",
                v.remote_endpoint AS \"RemoteEndpoint\",
                v.status AS \"Status\",
                v.region_id AS \"RegionId\",
                r.name AS \"RegionName\"
            FROM ipam.vpn_connections v
            INNER JOIN ipam.regions r ON r.id = v.region_id
            ORDER BY v.name;
            """;

        return GetOrSetCacheAsync("ipam:vpn:v1", () => QueryAsync<VpnConnectionDto>(sql, null, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyCollection<WifiNetworkDto>> GetWifiNetworksAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                w.id AS \"Id\",
                w.ssid AS \"Ssid\",
                w.region_id AS \"RegionId\",
                r.name AS \"RegionName\",
                w.security AS \"Security\",
                w.vlan_id AS \"VlanId\",
                vlan.number AS \"VlanNumber\",
                w.controller AS \"Controller\",
                w.coverage_zone AS \"CoverageZone\"
            FROM ipam.wifi_networks w
            INNER JOIN ipam.regions r ON r.id = w.region_id
            LEFT JOIN ipam.vlans vlan ON vlan.id = w.vlan_id
            ORDER BY w.ssid;
            """;

        return GetOrSetCacheAsync("ipam:wifi:v1", () => QueryAsync<WifiNetworkDto>(sql, null, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyCollection<ProviderDto>> GetProvidersAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                p.id AS \"Id\",
                p.name AS \"Name\",
                p.service_type AS \"ServiceType\",
                p.contact_email AS \"ContactEmail\",
                p.phone AS \"Phone\"
            FROM ipam.providers p
            ORDER BY p.name;
            """;

        return GetOrSetCacheAsync("ipam:providers:v1", () => QueryAsync<ProviderDto>(sql, null, cancellationToken), cancellationToken);
    }

    public Task<IReadOnlyCollection<VirtualMachineDto>> GetVirtualMachinesAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT
                vm.id AS \"Id\",
                vm.name AS \"Name\",
                vm.cluster_name AS \"Cluster\",
                vm.region_id AS \"RegionId\",
                region.name AS \"RegionName\",
                vm.cpu AS \"Cpu\",
                vm.memory_gb AS \"MemoryGb\",
                vm.status AS \"Status\",
                vm.provider_id AS \"ProviderId\",
                provider.name AS \"ProviderName\",
                vm.primary_ip_id AS \"PrimaryIpId\",
                ip.address AS \"PrimaryIpAddress\"
            FROM ipam.virtual_machines vm
            INNER JOIN ipam.regions region ON region.id = vm.region_id
            LEFT JOIN ipam.providers provider ON provider.id = vm.provider_id
            LEFT JOIN ipam.ip_addresses ip ON ip.id = vm.primary_ip_id
            ORDER BY vm.name;
            """;

        return GetOrSetCacheAsync("ipam:vms:v1", () => QueryAsync<VirtualMachineDto>(sql, null, cancellationToken), cancellationToken);
    }

    private async Task<IReadOnlyCollection<T>> QueryAsync<T>(
        string sql,
        object? parameters,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);

        var command = new CommandDefinition(sql, parameters, cancellationToken: cancellationToken);
        var result = await connection.QueryAsync<T>(command);
        return result.ToArray();
    }

    private async Task<T> GetOrSetCacheAsync<T>(
        string key,
        Func<Task<T>> factory,
        CancellationToken cancellationToken) where T : class
    {
        var cached = await distributedCache.GetStringAsync(key, cancellationToken);

        if (!string.IsNullOrWhiteSpace(cached))
        {
            var cachedValue = JsonSerializer.Deserialize<T>(cached, CacheJsonOptions);
            if (cachedValue is not null)
            {
                return cachedValue;
            }
        }

        var value = await factory();

        try
        {
            var serialized = JsonSerializer.Serialize(value, CacheJsonOptions);
            var options = new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(20)
            };

            await distributedCache.SetStringAsync(key, serialized, options, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Failed to write IPAM cache for key {CacheKey}", key);
        }

        return value;
    }
}
