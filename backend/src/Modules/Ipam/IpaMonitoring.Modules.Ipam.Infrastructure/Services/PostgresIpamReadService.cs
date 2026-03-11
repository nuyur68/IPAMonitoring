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
    private const string SnapshotCacheKey = "ipam:snapshot:v2";
    private static readonly JsonSerializerOptions CacheJsonOptions = new(JsonSerializerDefaults.Web);

    public Task<IpamSnapshotDto> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        return GetOrSetCacheAsync(
            SnapshotCacheKey,
            async () =>
            {
                var regions = await QueryAsync<RegionDto>(
                    """
                    SELECT
                        region.id AS "Id",
                        region.name AS "Name",
                        COALESCE(region.description, '') AS "Description",
                        COUNT(datacenter.id)::int AS "DatacenterCount"
                    FROM ipam.regions region
                    LEFT JOIN ipam.datacenters datacenter ON datacenter.region_id = region.id
                    GROUP BY region.id, region.name, region.description
                    ORDER BY region.name;
                    """,
                    cancellationToken);

                var datacenters = await QueryAsync<DatacenterDto>(
                    """
                    SELECT
                        datacenter.id AS "Id",
                        datacenter.name AS "Name",
                        datacenter.region_id AS "RegionId",
                        region.name AS "RegionName",
                        datacenter.address AS "Address",
                        COALESCE(datacenter.description, '') AS "Description",
                        COUNT(rack.id)::int AS "RackCount"
                    FROM ipam.datacenters datacenter
                    INNER JOIN ipam.regions region ON region.id = datacenter.region_id
                    LEFT JOIN ipam.racks rack ON rack.datacenter_id = datacenter.id
                    GROUP BY datacenter.id, datacenter.name, datacenter.region_id, region.name, datacenter.address, datacenter.description
                    ORDER BY datacenter.name;
                    """,
                    cancellationToken);

                var racks = await QueryAsync<RackDto>(
                    """
                    SELECT
                        rack.id AS "Id",
                        rack.name AS "Name",
                        rack.region_id AS "RegionId",
                        region.name AS "RegionName",
                        rack.datacenter_id AS "DatacenterId",
                        datacenter.name AS "DatacenterName",
                        rack.identifier AS "Identifier",
                        rack.unit_count AS "UnitCount",
                        COUNT(device.id)::int AS "DeviceCount",
                        COALESCE(rack.description, '') AS "Description"
                    FROM ipam.racks rack
                    INNER JOIN ipam.regions region ON region.id = rack.region_id
                    INNER JOIN ipam.datacenters datacenter ON datacenter.id = rack.datacenter_id
                    LEFT JOIN ipam.devices device ON device.rack_id = rack.id
                    GROUP BY
                        rack.id,
                        rack.name,
                        rack.region_id,
                        region.name,
                        rack.datacenter_id,
                        datacenter.name,
                        rack.identifier,
                        rack.unit_count,
                        rack.description
                    ORDER BY rack.name;
                    """,
                    cancellationToken);

                var devices = await QueryAsync<NetworkDeviceDto>(
                    """
                    SELECT
                        device.id AS "Id",
                        device.name AS "Name",
                        device.region_id AS "RegionId",
                        region.name AS "RegionName",
                        device.datacenter_id AS "DatacenterId",
                        datacenter.name AS "DatacenterName",
                        device.rack_id AS "RackId",
                        rack.name AS "RackName",
                        device.rack_unit_start AS "RackUnitStart",
                        device.rack_unit_size AS "RackUnitSize",
                        device.category AS "Category",
                        COALESCE(device.description, '') AS "Description",
                        COUNT(interface.id)::int AS "InterfaceCount"
                    FROM ipam.devices device
                    INNER JOIN ipam.regions region ON region.id = device.region_id
                    INNER JOIN ipam.datacenters datacenter ON datacenter.id = device.datacenter_id
                    LEFT JOIN ipam.racks rack ON rack.id = device.rack_id
                    LEFT JOIN ipam.interfaces interface ON interface.device_id = device.id
                    GROUP BY
                        device.id,
                        device.name,
                        device.region_id,
                        region.name,
                        device.datacenter_id,
                        datacenter.name,
                        device.rack_id,
                        rack.name,
                        device.rack_unit_start,
                        device.rack_unit_size,
                        device.category,
                        device.description
                    ORDER BY device.name;
                    """,
                    cancellationToken);

                var cables = await QueryAsync<CableDto>(
                    """
                    SELECT
                        cable.id AS "Id",
                        cable.name AS "Name",
                        cable.device_id AS "DeviceId",
                        device.name AS "DeviceName",
                        cable.interface_id AS "InterfaceId",
                        interface.name AS "InterfaceName",
                        cable.cable_type AS "CableType",
                        COALESCE(cable.note, '') AS "Note"
                    FROM ipam.cables cable
                    INNER JOIN ipam.devices device ON device.id = cable.device_id
                    LEFT JOIN ipam.interfaces interface ON interface.id = cable.interface_id
                    ORDER BY cable.name;
                    """,
                    cancellationToken);

                var interfaces = await QueryAsync<DeviceInterfaceDto>(
                    """
                    SELECT
                        interface.id AS "Id",
                        interface.name AS "Name",
                        interface.device_id AS "DeviceId",
                        device.name AS "DeviceName",
                        interface.interface_type AS "InterfaceType",
                        cable.id AS "CableId",
                        cable.name AS "CableName",
                        COALESCE(interface.description, '') AS "Description"
                    FROM ipam.interfaces interface
                    INNER JOIN ipam.devices device ON device.id = interface.device_id
                    LEFT JOIN ipam.cables cable ON cable.interface_id = interface.id
                    ORDER BY device.name, interface.name;
                    """,
                    cancellationToken);

                var prefixes = await QueryAsync<PrefixDto>(
                    """
                    SELECT
                        prefix.id AS "Id",
                        prefix.cidr AS "Prefix",
                        COUNT(ip.id)::int AS "ChildCount",
                        prefix.region_id AS "RegionId",
                        region.name AS "RegionName",
                        prefix.datacenter_id AS "DatacenterId",
                        datacenter.name AS "DatacenterName",
                        COALESCE(prefix.description, '') AS "Description"
                    FROM ipam.prefixes prefix
                    INNER JOIN ipam.regions region ON region.id = prefix.region_id
                    INNER JOIN ipam.datacenters datacenter ON datacenter.id = prefix.datacenter_id
                    LEFT JOIN ipam.ip_addresses ip ON ip.prefix_id = prefix.id
                    GROUP BY
                        prefix.id,
                        prefix.cidr,
                        prefix.region_id,
                        region.name,
                        prefix.datacenter_id,
                        datacenter.name,
                        prefix.description
                    ORDER BY prefix.cidr;
                    """,
                    cancellationToken);

                var ipAddresses = await QueryAsync<IpAddressDto>(
                    """
                    SELECT
                        ip.id AS "Id",
                        ip.address AS "Address",
                        ip.prefix_id AS "PrefixId",
                        prefix.cidr AS "Prefix",
                        COALESCE(ip.dns_name, '') AS "DnsName",
                        COALESCE(ip.vrf, '') AS "Vrf",
                        COALESCE(ip.service, '') AS "Service",
                        COALESCE(ip.description, '') AS "Description"
                    FROM ipam.ip_addresses ip
                    INNER JOIN ipam.prefixes prefix ON prefix.id = ip.prefix_id
                    ORDER BY ip.address;
                    """,
                    cancellationToken);

                var vlans = await QueryAsync<VlanDto>(
                    """
                    SELECT
                        vlan.id AS "Id",
                        vlan.vlan_number AS "Number",
                        vlan.name AS "Name",
                        vlan.region_id AS "RegionId",
                        region.name AS "RegionName",
                        vlan.datacenter_id AS "DatacenterId",
                        datacenter.name AS "DatacenterName",
                        vlan.prefix_id AS "PrefixId",
                        prefix.cidr AS "Prefix",
                        COALESCE(vlan.description, '') AS "Description"
                    FROM ipam.vlans vlan
                    INNER JOIN ipam.regions region ON region.id = vlan.region_id
                    INNER JOIN ipam.datacenters datacenter ON datacenter.id = vlan.datacenter_id
                    LEFT JOIN ipam.prefixes prefix ON prefix.id = vlan.prefix_id
                    ORDER BY vlan.vlan_number;
                    """,
                    cancellationToken);

                var vpnTunnels = await QueryAsync<VpnConnectionDto>(
                    """
                    SELECT
                        tunnel.id AS "Id",
                        tunnel.name AS "Name",
                        tunnel.datacenter_id AS "DatacenterId",
                        datacenter.name AS "DatacenterName",
                        tunnel.device_id AS "DeviceId",
                        device.name AS "DeviceName",
                        tunnel.vpn_type AS "VpnType",
                        COALESCE(tunnel.description, '') AS "Description"
                    FROM ipam.vpn_tunnels tunnel
                    INNER JOIN ipam.datacenters datacenter ON datacenter.id = tunnel.datacenter_id
                    INNER JOIN ipam.devices device ON device.id = tunnel.device_id
                    ORDER BY tunnel.name;
                    """,
                    cancellationToken);

                var corporateVpns = await QueryAsync<CorporateVpnDto>(
                    """
                    SELECT
                        vpn.id AS "Id",
                        vpn.name AS "Name",
                        vpn.vpn_type AS "VpnType",
                        COUNT(link.device_id)::int AS "DeviceCount",
                        COALESCE(string_agg(link.device_id::text, ','), '') AS "DeviceIdsCsv",
                        COALESCE(string_agg(device.name, ', ' ORDER BY device.name), '') AS "DeviceNames"
                    FROM ipam.corporate_vpns vpn
                    LEFT JOIN ipam.corporate_vpn_devices link ON link.corporate_vpn_id = vpn.id
                    LEFT JOIN ipam.devices device ON device.id = link.device_id
                    GROUP BY vpn.id, vpn.name, vpn.vpn_type
                    ORDER BY vpn.name;
                    """,
                    cancellationToken);

                var virtualMachines = await QueryAsync<VirtualMachineDto>(
                    """
                    SELECT
                        vm.id AS "Id",
                        vm.name AS "Name",
                        vm.region_id AS "RegionId",
                        region.name AS "RegionName",
                        vm.datacenter_id AS "DatacenterId",
                        datacenter.name AS "DatacenterName",
                        vm.cluster_name AS "ClusterName",
                        vm.primary_ip_address AS "PrimaryIpAddress",
                        vm.cpu AS "Cpu",
                        vm.memory_gb AS "MemoryGb",
                        vm.status AS "Status",
                        COALESCE(vm.description, '') AS "Description"
                    FROM ipam.virtual_machines vm
                    INNER JOIN ipam.regions region ON region.id = vm.region_id
                    INNER JOIN ipam.datacenters datacenter ON datacenter.id = vm.datacenter_id
                    ORDER BY vm.name;
                    """,
                    cancellationToken);

                return new IpamSnapshotDto(
                    regions,
                    datacenters,
                    racks,
                    devices,
                    cables,
                    interfaces,
                    prefixes,
                    ipAddresses,
                    vlans,
                    vpnTunnels,
                    corporateVpns,
                    virtualMachines);
            },
            cancellationToken);
    }

    public async Task<IReadOnlyCollection<ChangeJournalEntryDto>> GetChangeJournalAsync(
        string? userLogin,
        int take = 200,
        CancellationToken cancellationToken = default)
    {
        var normalizedTake = Math.Clamp(take, 1, 1000);
        var normalizedLogin = string.IsNullOrWhiteSpace(userLogin) ? null : userLogin.Trim();

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await EnsureChangeJournalObjectsAsync(connection, cancellationToken);
        var command = new CommandDefinition(
            """
            SELECT
                journal.id AS "Id",
                journal.happened_at AS "HappenedAt",
                journal.user_login AS "UserLogin",
                journal.user_full_name AS "UserFullName",
                journal.action AS "Action",
                journal.resource AS "Resource",
                journal.entity_id AS "EntityId",
                journal.entity_name AS "EntityName"
            FROM ipam.change_journal journal
            WHERE (@UserLogin IS NULL OR journal.user_login = @UserLogin)
            ORDER BY journal.happened_at DESC
            LIMIT @Take;
            """,
            new
            {
                UserLogin = normalizedLogin,
                Take = normalizedTake
            },
            cancellationToken: cancellationToken);

        var result = await connection.QueryAsync<ChangeJournalEntryDto>(command);
        return result.ToArray();
    }

    private static Task EnsureChangeJournalObjectsAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        return connection.ExecuteAsync(new CommandDefinition(
            """
            CREATE SCHEMA IF NOT EXISTS ipam;

            CREATE TABLE IF NOT EXISTS ipam.change_journal (
                id UUID PRIMARY KEY,
                happened_at TIMESTAMPTZ NOT NULL DEFAULT NOW(),
                user_login TEXT NOT NULL,
                user_full_name TEXT NOT NULL,
                action TEXT NOT NULL CHECK (action IN ('added', 'updated', 'deleted')),
                resource TEXT NOT NULL,
                entity_id UUID NULL,
                entity_name TEXT NOT NULL
            );

            ALTER TABLE ipam.change_journal ADD COLUMN IF NOT EXISTS happened_at TIMESTAMPTZ NOT NULL DEFAULT NOW();
            ALTER TABLE ipam.change_journal ADD COLUMN IF NOT EXISTS user_login TEXT NOT NULL DEFAULT 'system';
            ALTER TABLE ipam.change_journal ADD COLUMN IF NOT EXISTS user_full_name TEXT NOT NULL DEFAULT 'System';
            ALTER TABLE ipam.change_journal ADD COLUMN IF NOT EXISTS action TEXT NOT NULL DEFAULT 'updated';
            ALTER TABLE ipam.change_journal ADD COLUMN IF NOT EXISTS resource TEXT NOT NULL DEFAULT 'unknown';
            ALTER TABLE ipam.change_journal ADD COLUMN IF NOT EXISTS entity_id UUID NULL;
            ALTER TABLE ipam.change_journal ADD COLUMN IF NOT EXISTS entity_name TEXT NOT NULL DEFAULT 'unknown';

            UPDATE ipam.change_journal
            SET user_login = COALESCE(NULLIF(TRIM(user_login), ''), 'system'),
                user_full_name = COALESCE(NULLIF(TRIM(user_full_name), ''), 'System'),
                action = CASE
                    WHEN LOWER(TRIM(COALESCE(action, ''))) IN ('added', 'updated', 'deleted') THEN LOWER(TRIM(action))
                    WHEN LOWER(TRIM(COALESCE(action, ''))) IN ('add', 'create', 'created') THEN 'added'
                    WHEN LOWER(TRIM(COALESCE(action, ''))) IN ('update', 'updated', 'modify', 'modified', 'edit', 'edited') THEN 'updated'
                    WHEN LOWER(TRIM(COALESCE(action, ''))) IN ('delete', 'deleted', 'remove', 'removed') THEN 'deleted'
                    ELSE 'updated'
                END,
                resource = COALESCE(NULLIF(TRIM(resource), ''), 'unknown'),
                entity_name = COALESCE(NULLIF(TRIM(entity_name), ''), 'unknown');

            CREATE INDEX IF NOT EXISTS idx_change_journal_happened_at ON ipam.change_journal(happened_at DESC);
            CREATE INDEX IF NOT EXISTS idx_change_journal_user_login ON ipam.change_journal(user_login);
            """,
            cancellationToken: cancellationToken));
    }

    private async Task<IReadOnlyCollection<T>> QueryAsync<T>(string sql, CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        var command = new CommandDefinition(sql, cancellationToken: cancellationToken);
        var result = await connection.QueryAsync<T>(command);
        return result.ToArray();
    }

    private async Task<T> GetOrSetCacheAsync<T>(
        string key,
        Func<Task<T>> factory,
        CancellationToken cancellationToken) where T : class
    {
        string? cached = null;

        try
        {
            cached = await distributedCache.GetStringAsync(key, cancellationToken);
            if (!string.IsNullOrWhiteSpace(cached))
            {
                var snapshot = JsonSerializer.Deserialize<T>(cached, CacheJsonOptions);
                if (snapshot is not null)
                {
                    return snapshot;
                }
            }
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Failed to read IPAM snapshot cache");
        }

        var value = await factory();

        try
        {
            await distributedCache.SetStringAsync(
                key,
                JsonSerializer.Serialize(value, CacheJsonOptions),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(15)
                },
                cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Failed to cache IPAM snapshot");
        }

        return value;
    }
}
