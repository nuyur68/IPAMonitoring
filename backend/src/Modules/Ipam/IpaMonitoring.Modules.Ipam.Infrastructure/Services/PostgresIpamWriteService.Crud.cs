using System.Text.Json;
using System.Net;
using Dapper;
using Npgsql;

namespace IpaMonitoring.Modules.Ipam.Infrastructure.Services;

public sealed partial class PostgresIpamWriteService
{
    private static async Task<EntityMutationResult?> CreateRegionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var name = RequireString(data, "name");
        var description = OptionalString(data, "description");

        var inserted = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.regions (id, name, description)
            VALUES (@Id, @Name, @Description);
            """,
            new { Id = id, Name = name, Description = description },
            transaction,
            cancellationToken: cancellationToken));

        return inserted > 0 ? new EntityMutationResult(id, name) : null;
    }

    private static async Task<EntityMutationResult?> CreateDatacenterAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var name = RequireString(data, "name");
        var regionId = RequireGuid(data, "regionId");
        var address = RequireString(data, "address");
        var description = OptionalString(data, "description");

        var inserted = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.datacenters (id, region_id, name, address, description)
            VALUES (@Id, @RegionId, @Name, @Address, @Description);
            """,
            new
            {
                Id = id,
                RegionId = regionId,
                Name = name,
                Address = address,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return inserted > 0 ? new EntityMutationResult(id, name) : null;
    }

    private static async Task<EntityMutationResult?> CreateRackAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var name = RequireString(data, "name");
        var regionId = RequireGuid(data, "regionId");
        var datacenterId = RequireGuid(data, "datacenterId");
        var identifier = RequireString(data, "identifier");
        var unitCount = RequireInt(data, "unitCount");
        var description = OptionalString(data, "description");

        var inserted = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.racks (id, region_id, datacenter_id, name, identifier, unit_count, description)
            VALUES (@Id, @RegionId, @DatacenterId, @Name, @Identifier, @UnitCount, @Description);
            """,
            new
            {
                Id = id,
                RegionId = regionId,
                DatacenterId = datacenterId,
                Name = name,
                Identifier = identifier,
                UnitCount = unitCount,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return inserted > 0 ? new EntityMutationResult(id, name) : null;
    }

    private static async Task<EntityMutationResult?> CreateDeviceAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var name = RequireString(data, "name");
        var regionId = RequireGuid(data, "regionId");
        var datacenterId = RequireGuid(data, "datacenterId");
        var rackId = OptionalGuid(data, "rackId");
        var rackUnitStart = OptionalInt(data, "rackUnitStart");
        var rackUnitSize = OptionalInt(data, "rackUnitSize") ?? 1;
        var category = RequireString(data, "category");
        var description = OptionalString(data, "description");

        var inserted = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.devices (id, region_id, datacenter_id, rack_id, rack_unit_start, rack_unit_size, name, category, description)
            VALUES (@Id, @RegionId, @DatacenterId, @RackId, @RackUnitStart, @RackUnitSize, @Name, @Category, @Description);
            """,
            new
            {
                Id = id,
                RegionId = regionId,
                DatacenterId = datacenterId,
                RackId = rackId,
                RackUnitStart = rackUnitStart,
                RackUnitSize = rackUnitSize,
                Name = name,
                Category = category,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return inserted > 0 ? new EntityMutationResult(id, name) : null;
    }

    private static async Task<EntityMutationResult?> CreateInterfaceAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var deviceId = RequireGuid(data, "deviceId");
        var name = RequireString(data, "name");
        var interfaceType = RequireString(data, "interfaceType");
        var description = OptionalString(data, "description");

        var inserted = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.interfaces (id, device_id, name, interface_type, description)
            VALUES (@Id, @DeviceId, @Name, @InterfaceType, @Description);
            """,
            new
            {
                Id = id,
                DeviceId = deviceId,
                Name = name,
                InterfaceType = interfaceType,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return inserted > 0 ? new EntityMutationResult(id, name) : null;
    }

    private static async Task<EntityMutationResult?> CreateCableAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var name = RequireString(data, "name");
        var deviceId = RequireGuid(data, "deviceId");
        var interfaceId = OptionalGuid(data, "interfaceId");
        var cableType = RequireString(data, "cableType");
        var note = OptionalString(data, "note");

        var inserted = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.cables (id, device_id, interface_id, name, cable_type, note)
            VALUES (@Id, @DeviceId, @InterfaceId, @Name, @CableType, @Note);
            """,
            new
            {
                Id = id,
                DeviceId = deviceId,
                InterfaceId = interfaceId,
                Name = name,
                CableType = cableType,
                Note = note
            },
            transaction,
            cancellationToken: cancellationToken));

        return inserted > 0 ? new EntityMutationResult(id, name) : null;
    }

    private static async Task<EntityMutationResult?> CreatePrefixAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var prefix = NormalizeCidr(RequireString(data, "prefix"));
        var regionId = RequireGuid(data, "regionId");
        var datacenterId = RequireGuid(data, "datacenterId");
        var description = OptionalString(data, "description");

        var inserted = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.prefixes (id, cidr, region_id, datacenter_id, description)
            VALUES (@Id, @Prefix, @RegionId, @DatacenterId, @Description);
            """,
            new
            {
                Id = id,
                Prefix = prefix,
                RegionId = regionId,
                DatacenterId = datacenterId,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return inserted > 0 ? new EntityMutationResult(id, prefix) : null;
    }

    private static async Task<EntityMutationResult?> CreateIpAddressAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var prefixId = RequireGuid(data, "prefixId");
        var address = NormalizeIpAddress(RequireString(data, "address"));
        var dnsName = OptionalString(data, "dnsName");
        var vrf = OptionalString(data, "vrf");
        var service = OptionalString(data, "service");
        var description = OptionalString(data, "description");
        var prefixCidr = await LoadPrefixCidrAsync(connection, transaction, prefixId, cancellationToken);

        if (!IsAddressInsidePrefix(address, prefixCidr))
        {
            throw new InvalidOperationException($"IP-адрес '{address}' не входит в выбранный префикс '{prefixCidr}'.");
        }

        var inserted = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.ip_addresses (id, prefix_id, address, dns_name, vrf, service, description)
            VALUES (@Id, @PrefixId, @Address, @DnsName, @Vrf, @Service, @Description);
            """,
            new
            {
                Id = id,
                PrefixId = prefixId,
                Address = address,
                DnsName = dnsName,
                Vrf = vrf,
                Service = service,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return inserted > 0 ? new EntityMutationResult(id, address) : null;
    }

    private static async Task<EntityMutationResult?> CreateVlanAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var number = RequireInt(data, "number");
        var name = RequireString(data, "name");
        var regionId = RequireGuid(data, "regionId");
        var datacenterId = RequireGuid(data, "datacenterId");
        var prefixId = OptionalGuid(data, "prefixId");
        var description = OptionalString(data, "description");

        var inserted = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.vlans (id, vlan_number, name, region_id, datacenter_id, prefix_id, description)
            VALUES (@Id, @Number, @Name, @RegionId, @DatacenterId, @PrefixId, @Description);
            """,
            new
            {
                Id = id,
                Number = number,
                Name = name,
                RegionId = regionId,
                DatacenterId = datacenterId,
                PrefixId = prefixId,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return inserted > 0 ? new EntityMutationResult(id, $"{name} ({number})") : null;
    }

    private static async Task<EntityMutationResult?> CreateVpnTunnelAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var name = RequireString(data, "name");
        var datacenterId = RequireGuid(data, "datacenterId");
        var deviceId = RequireGuid(data, "deviceId");
        var vpnType = RequireString(data, "vpnType");
        var description = OptionalString(data, "description");

        var inserted = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.vpn_tunnels (id, name, datacenter_id, device_id, vpn_type, description)
            VALUES (@Id, @Name, @DatacenterId, @DeviceId, @VpnType, @Description);
            """,
            new
            {
                Id = id,
                Name = name,
                DatacenterId = datacenterId,
                DeviceId = deviceId,
                VpnType = vpnType,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return inserted > 0 ? new EntityMutationResult(id, name) : null;
    }

    private static async Task<EntityMutationResult?> CreateCorporateVpnAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var name = RequireString(data, "name");
        var vpnType = RequireString(data, "vpnType");
        var description = OptionalString(data, "description");
        var deviceIds = OptionalGuidArray(data, "deviceIds");

        var inserted = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.corporate_vpns (id, name, vpn_type, description)
            VALUES (@Id, @Name, @VpnType, @Description);
            """,
            new
            {
                Id = id,
                Name = name,
                VpnType = vpnType,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        if (inserted == 0)
        {
            return null;
        }

        foreach (var deviceId in deviceIds)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO ipam.corporate_vpn_devices (corporate_vpn_id, device_id)
                VALUES (@CorporateVpnId, @DeviceId)
                ON CONFLICT DO NOTHING;
                """,
                new
                {
                    CorporateVpnId = id,
                    DeviceId = deviceId
                },
                transaction,
                cancellationToken: cancellationToken));
        }

        return new EntityMutationResult(id, name);
    }

    private static async Task<EntityMutationResult?> CreateVirtualMachineAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var name = RequireString(data, "name");
        var regionId = RequireGuid(data, "regionId");
        var datacenterId = RequireGuid(data, "datacenterId");
        var clusterName = RequireString(data, "clusterName");
        var primaryIpAddress = OptionalStringOrNull(data, "primaryIpAddress");
        var cpu = RequireInt(data, "cpu");
        var memoryGb = RequireInt(data, "memoryGb");
        var status = RequireString(data, "status");
        var description = OptionalString(data, "description");

        var inserted = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.virtual_machines (id, name, region_id, datacenter_id, cluster_name, primary_ip_address, cpu, memory_gb, status, description)
            VALUES (@Id, @Name, @RegionId, @DatacenterId, @ClusterName, @PrimaryIpAddress, @Cpu, @MemoryGb, @Status, @Description);
            """,
            new
            {
                Id = id,
                Name = name,
                RegionId = regionId,
                DatacenterId = datacenterId,
                ClusterName = clusterName,
                PrimaryIpAddress = primaryIpAddress,
                Cpu = cpu,
                MemoryGb = memoryGb,
                Status = status,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return inserted > 0 ? new EntityMutationResult(id, name) : null;
    }

    private static async Task<string?> UpdateRegionAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid id,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var name = RequireString(data, "name");
        var description = OptionalString(data, "description");

        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE ipam.regions
            SET name = @Name,
                description = @Description
            WHERE id = @Id;
            """,
            new { Id = id, Name = name, Description = description },
            transaction,
            cancellationToken: cancellationToken));

        return updated > 0 ? name : null;
    }

    private static async Task<string?> UpdateDatacenterAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid id,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var name = RequireString(data, "name");
        var regionId = RequireGuid(data, "regionId");
        var address = RequireString(data, "address");
        var description = OptionalString(data, "description");

        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE ipam.datacenters
            SET region_id = @RegionId,
                name = @Name,
                address = @Address,
                description = @Description
            WHERE id = @Id;
            """,
            new
            {
                Id = id,
                RegionId = regionId,
                Name = name,
                Address = address,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return updated > 0 ? name : null;
    }

    private static async Task<string?> UpdateRackAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid id,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var name = RequireString(data, "name");
        var regionId = RequireGuid(data, "regionId");
        var datacenterId = RequireGuid(data, "datacenterId");
        var identifier = RequireString(data, "identifier");
        var unitCount = RequireInt(data, "unitCount");
        var description = OptionalString(data, "description");

        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE ipam.racks
            SET region_id = @RegionId,
                datacenter_id = @DatacenterId,
                name = @Name,
                identifier = @Identifier,
                unit_count = @UnitCount,
                description = @Description
            WHERE id = @Id;
            """,
            new
            {
                Id = id,
                RegionId = regionId,
                DatacenterId = datacenterId,
                Name = name,
                Identifier = identifier,
                UnitCount = unitCount,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return updated > 0 ? name : null;
    }

    private static async Task<string?> UpdateDeviceAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid id,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var name = RequireString(data, "name");
        var regionId = RequireGuid(data, "regionId");
        var datacenterId = RequireGuid(data, "datacenterId");
        var rackId = OptionalGuid(data, "rackId");
        var rackUnitStart = OptionalInt(data, "rackUnitStart");
        var rackUnitSize = OptionalInt(data, "rackUnitSize") ?? 1;
        var category = RequireString(data, "category");
        var description = OptionalString(data, "description");

        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE ipam.devices
            SET region_id = @RegionId,
                datacenter_id = @DatacenterId,
                rack_id = @RackId,
                rack_unit_start = @RackUnitStart,
                rack_unit_size = @RackUnitSize,
                name = @Name,
                category = @Category,
                description = @Description
            WHERE id = @Id;
            """,
            new
            {
                Id = id,
                RegionId = regionId,
                DatacenterId = datacenterId,
                RackId = rackId,
                RackUnitStart = rackUnitStart,
                RackUnitSize = rackUnitSize,
                Name = name,
                Category = category,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return updated > 0 ? name : null;
    }

    private static async Task<string?> UpdateInterfaceAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid id,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var name = RequireString(data, "name");
        var deviceId = RequireGuid(data, "deviceId");
        var interfaceType = RequireString(data, "interfaceType");
        var description = OptionalString(data, "description");

        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE ipam.interfaces
            SET device_id = @DeviceId,
                name = @Name,
                interface_type = @InterfaceType,
                description = @Description
            WHERE id = @Id;
            """,
            new
            {
                Id = id,
                DeviceId = deviceId,
                Name = name,
                InterfaceType = interfaceType,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return updated > 0 ? name : null;
    }

    private static async Task<string?> UpdateCableAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid id,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var name = RequireString(data, "name");
        var deviceId = RequireGuid(data, "deviceId");
        var interfaceId = OptionalGuid(data, "interfaceId");
        var cableType = RequireString(data, "cableType");
        var note = OptionalString(data, "note");

        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE ipam.cables
            SET device_id = @DeviceId,
                interface_id = @InterfaceId,
                name = @Name,
                cable_type = @CableType,
                note = @Note
            WHERE id = @Id;
            """,
            new
            {
                Id = id,
                DeviceId = deviceId,
                InterfaceId = interfaceId,
                Name = name,
                CableType = cableType,
                Note = note
            },
            transaction,
            cancellationToken: cancellationToken));

        return updated > 0 ? name : null;
    }

    private static async Task<string?> UpdatePrefixAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid id,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var prefix = NormalizeCidr(RequireString(data, "prefix"));
        var regionId = RequireGuid(data, "regionId");
        var datacenterId = RequireGuid(data, "datacenterId");
        var description = OptionalString(data, "description");

        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE ipam.prefixes
            SET cidr = @Prefix,
                region_id = @RegionId,
                datacenter_id = @DatacenterId,
                description = @Description
            WHERE id = @Id;
            """,
            new
            {
                Id = id,
                Prefix = prefix,
                RegionId = regionId,
                DatacenterId = datacenterId,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return updated > 0 ? prefix : null;
    }

    private static async Task<string?> UpdateIpAddressAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid id,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var prefixId = RequireGuid(data, "prefixId");
        var address = NormalizeIpAddress(RequireString(data, "address"));
        var dnsName = OptionalString(data, "dnsName");
        var vrf = OptionalString(data, "vrf");
        var service = OptionalString(data, "service");
        var description = OptionalString(data, "description");
        var prefixCidr = await LoadPrefixCidrAsync(connection, transaction, prefixId, cancellationToken);

        if (!IsAddressInsidePrefix(address, prefixCidr))
        {
            throw new InvalidOperationException($"IP-адрес '{address}' не входит в выбранный префикс '{prefixCidr}'.");
        }

        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE ipam.ip_addresses
            SET prefix_id = @PrefixId,
                address = @Address,
                dns_name = @DnsName,
                vrf = @Vrf,
                service = @Service,
                description = @Description
            WHERE id = @Id;
            """,
            new
            {
                Id = id,
                PrefixId = prefixId,
                Address = address,
                DnsName = dnsName,
                Vrf = vrf,
                Service = service,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return updated > 0 ? address : null;
    }

    private static async Task<string?> UpdateVlanAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid id,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var number = RequireInt(data, "number");
        var name = RequireString(data, "name");
        var regionId = RequireGuid(data, "regionId");
        var datacenterId = RequireGuid(data, "datacenterId");
        var prefixId = OptionalGuid(data, "prefixId");
        var description = OptionalString(data, "description");

        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE ipam.vlans
            SET vlan_number = @Number,
                name = @Name,
                region_id = @RegionId,
                datacenter_id = @DatacenterId,
                prefix_id = @PrefixId,
                description = @Description
            WHERE id = @Id;
            """,
            new
            {
                Id = id,
                Number = number,
                Name = name,
                RegionId = regionId,
                DatacenterId = datacenterId,
                PrefixId = prefixId,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return updated > 0 ? $"{name} ({number})" : null;
    }

    private static async Task<string?> UpdateVpnTunnelAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid id,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var name = RequireString(data, "name");
        var datacenterId = RequireGuid(data, "datacenterId");
        var deviceId = RequireGuid(data, "deviceId");
        var vpnType = RequireString(data, "vpnType");
        var description = OptionalString(data, "description");

        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE ipam.vpn_tunnels
            SET name = @Name,
                datacenter_id = @DatacenterId,
                device_id = @DeviceId,
                vpn_type = @VpnType,
                description = @Description
            WHERE id = @Id;
            """,
            new
            {
                Id = id,
                Name = name,
                DatacenterId = datacenterId,
                DeviceId = deviceId,
                VpnType = vpnType,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return updated > 0 ? name : null;
    }

    private static async Task<string?> UpdateCorporateVpnAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid id,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var name = RequireString(data, "name");
        var vpnType = RequireString(data, "vpnType");
        var description = OptionalString(data, "description");
        var deviceIds = OptionalGuidArray(data, "deviceIds");

        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE ipam.corporate_vpns
            SET name = @Name,
                vpn_type = @VpnType,
                description = @Description
            WHERE id = @Id;
            """,
            new
            {
                Id = id,
                Name = name,
                VpnType = vpnType,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        if (updated == 0)
        {
            return null;
        }

        await connection.ExecuteAsync(new CommandDefinition(
            "DELETE FROM ipam.corporate_vpn_devices WHERE corporate_vpn_id = @CorporateVpnId;",
            new { CorporateVpnId = id },
            transaction,
            cancellationToken: cancellationToken));

        foreach (var deviceId in deviceIds)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO ipam.corporate_vpn_devices (corporate_vpn_id, device_id)
                VALUES (@CorporateVpnId, @DeviceId)
                ON CONFLICT DO NOTHING;
                """,
                new
                {
                    CorporateVpnId = id,
                    DeviceId = deviceId
                },
                transaction,
                cancellationToken: cancellationToken));
        }

        return name;
    }

    private static async Task<string?> UpdateVirtualMachineAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid id,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        var name = RequireString(data, "name");
        var regionId = RequireGuid(data, "regionId");
        var datacenterId = RequireGuid(data, "datacenterId");
        var clusterName = RequireString(data, "clusterName");
        var primaryIpAddress = OptionalStringOrNull(data, "primaryIpAddress");
        var cpu = RequireInt(data, "cpu");
        var memoryGb = RequireInt(data, "memoryGb");
        var status = RequireString(data, "status");
        var description = OptionalString(data, "description");

        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE ipam.virtual_machines
            SET name = @Name,
                region_id = @RegionId,
                datacenter_id = @DatacenterId,
                cluster_name = @ClusterName,
                primary_ip_address = @PrimaryIpAddress,
                cpu = @Cpu,
                memory_gb = @MemoryGb,
                status = @Status,
                description = @Description
            WHERE id = @Id;
            """,
            new
            {
                Id = id,
                Name = name,
                RegionId = regionId,
                DatacenterId = datacenterId,
                ClusterName = clusterName,
                PrimaryIpAddress = primaryIpAddress,
                Cpu = cpu,
                MemoryGb = memoryGb,
                Status = status,
                Description = description
            },
            transaction,
            cancellationToken: cancellationToken));

        return updated > 0 ? name : null;
    }

    private static async Task<IReadOnlyCollection<AuditEntityRef>> GetEntitiesForAuditAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string resource,
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken)
    {
        if (!ResourceTables.TryGetValue(resource, out var tableName) ||
            !ResourceNameExpressions.TryGetValue(resource, out var nameExpression))
        {
            return [];
        }

        var sql = $"SELECT id AS \"Id\", {nameExpression} AS \"Name\" FROM {tableName} WHERE id = ANY(@Ids);";
        var rows = await connection.QueryAsync<AuditEntityRef>(new CommandDefinition(
            sql,
            new { Ids = ids.ToArray() },
            transaction,
            cancellationToken: cancellationToken));

        return rows.ToArray();
    }

    private static async Task<string?> LoadEntityNameByIdAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string resource,
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!ResourceTables.TryGetValue(resource, out var tableName) ||
            !ResourceNameExpressions.TryGetValue(resource, out var nameExpression))
        {
            return null;
        }

        var sql = $"SELECT {nameExpression} FROM {tableName} WHERE id = @Id;";
        return await connection.QuerySingleOrDefaultAsync<string?>(new CommandDefinition(
            sql,
            new { Id = id },
            transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task WriteAuditEntryAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string actorLogin,
        string actorFullName,
        string action,
        string resource,
        Guid? entityId,
        string entityName,
        CancellationToken cancellationToken)
    {
        var normalizedLogin = string.IsNullOrWhiteSpace(actorLogin) ? "netadmin" : actorLogin.Trim();
        var normalizedFullName = string.IsNullOrWhiteSpace(actorFullName) ? "Иван Орлов" : actorFullName.Trim();

        try
        {
            await EnsureChangeJournalObjectsAsync(connection, transaction, cancellationToken);

            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO ipam.change_journal (id, happened_at, user_login, user_full_name, action, resource, entity_id, entity_name)
                VALUES (@Id, NOW(), @UserLogin, @UserFullName, @Action, @Resource, @EntityId, @EntityName);
                """,
                new
                {
                    Id = Guid.NewGuid(),
                    UserLogin = normalizedLogin,
                    UserFullName = normalizedFullName,
                    Action = action,
                    Resource = resource,
                    EntityId = entityId,
                    EntityName = string.IsNullOrWhiteSpace(entityName) ? (entityId?.ToString() ?? "unknown") : entityName.Trim()
                },
                transaction,
                cancellationToken: cancellationToken));
        }
        catch
        {
            // Journal write must not block CRUD operations.
        }
    }

    private static Task EnsureChangeJournalObjectsAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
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
            transaction: transaction,
            cancellationToken: cancellationToken));
    }

    private static async Task<string> LoadPrefixCidrAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid prefixId,
        CancellationToken cancellationToken)
    {
        var cidr = await connection.QuerySingleOrDefaultAsync<string?>(new CommandDefinition(
            "SELECT cidr FROM ipam.prefixes WHERE id = @Id;",
            new { Id = prefixId },
            transaction,
            cancellationToken: cancellationToken));

        if (string.IsNullOrWhiteSpace(cidr))
        {
            throw new InvalidOperationException("Выбранный префикс не найден.");
        }

        return NormalizeCidr(cidr);
    }

    private static string NormalizeIpAddress(string value)
    {
        var normalized = value.Trim();
        if (!IPAddress.TryParse(normalized, out var ipAddress))
        {
            throw new InvalidOperationException($"Некорректный IP-адрес '{value}'.");
        }

        return ipAddress.ToString();
    }

    private static string NormalizeCidr(string value)
    {
        var normalized = value.Trim();
        var parts = normalized.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 2)
        {
            throw new InvalidOperationException($"Некорректный префикс '{value}'. Используйте формат CIDR.");
        }

        if (!IPAddress.TryParse(parts[0], out var networkAddress))
        {
            throw new InvalidOperationException($"Некорректный адрес сети в префиксе '{value}'.");
        }

        if (!int.TryParse(parts[1], out var prefixLength))
        {
            throw new InvalidOperationException($"Некорректная маска в префиксе '{value}'.");
        }

        var maxBits = networkAddress.GetAddressBytes().Length * 8;
        if (prefixLength < 0 || prefixLength > maxBits)
        {
            throw new InvalidOperationException($"Маска префикса должна быть в диапазоне 0..{maxBits}.");
        }

        var maskedBytes = ApplyMask(networkAddress.GetAddressBytes(), prefixLength);
        if (!AreEqual(networkAddress.GetAddressBytes(), maskedBytes))
        {
            throw new InvalidOperationException($"Префикс '{value}' должен указывать на адрес сети.");
        }

        return $"{new IPAddress(maskedBytes)}/{prefixLength}";
    }

    private static bool IsAddressInsidePrefix(string address, string cidr)
    {
        var normalizedAddress = NormalizeIpAddress(address);
        var normalizedCidr = NormalizeCidr(cidr);
        var parts = normalizedCidr.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (!IPAddress.TryParse(normalizedAddress, out var ipAddress) || !IPAddress.TryParse(parts[0], out var networkAddress))
        {
            return false;
        }

        if (ipAddress.AddressFamily != networkAddress.AddressFamily || !int.TryParse(parts[1], out var prefixLength))
        {
            return false;
        }

        var mask = ApplyMask(ipAddress.GetAddressBytes(), prefixLength);
        var network = ApplyMask(networkAddress.GetAddressBytes(), prefixLength);
        return AreEqual(mask, network);
    }

    private static byte[] ApplyMask(byte[] bytes, int prefixLength)
    {
        var result = (byte[])bytes.Clone();
        var fullBytes = prefixLength / 8;
        var remainingBits = prefixLength % 8;

        if (fullBytes < result.Length && remainingBits > 0)
        {
            var bitMask = (byte)(0xff << (8 - remainingBits));
            result[fullBytes] = (byte)(result[fullBytes] & bitMask);
        }

        var startIndex = fullBytes + (remainingBits > 0 ? 1 : 0);
        for (var index = startIndex; index < result.Length; index++)
        {
            result[index] = 0;
        }

        return result;
    }

    private static bool AreEqual(byte[] left, byte[] right)
    {
        if (left.Length != right.Length)
        {
            return false;
        }

        for (var index = 0; index < left.Length; index++)
        {
            if (left[index] != right[index])
            {
                return false;
            }
        }

        return true;
    }

    private static string RequireString(JsonElement data, string fieldName)
    {
        if (!data.TryGetProperty(fieldName, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            throw new InvalidOperationException($"Поле '{fieldName}' обязательно.");
        }

        var text = value.GetString();
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException($"Поле '{fieldName}' обязательно.");
        }

        return text.Trim();
    }

    private static string OptionalString(JsonElement data, string fieldName)
    {
        if (!data.TryGetProperty(fieldName, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return string.Empty;
        }

        var text = value.GetString();
        return string.IsNullOrWhiteSpace(text) ? string.Empty : text.Trim();
    }

    private static string? OptionalStringOrNull(JsonElement data, string fieldName)
    {
        if (!data.TryGetProperty(fieldName, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        var text = value.GetString();
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    private static Guid RequireGuid(JsonElement data, string fieldName)
    {
        if (!data.TryGetProperty(fieldName, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            throw new InvalidOperationException($"Поле '{fieldName}' обязательно.");
        }

        if (value.ValueKind == JsonValueKind.String && Guid.TryParse(value.GetString(), out var guid))
        {
            return guid;
        }

        throw new InvalidOperationException($"Поле '{fieldName}' должно быть GUID.");
    }

    private static Guid? OptionalGuid(JsonElement data, string fieldName)
    {
        if (!data.TryGetProperty(fieldName, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.String)
        {
            var text = value.GetString();
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            if (Guid.TryParse(text, out var guid))
            {
                return guid;
            }
        }

        throw new InvalidOperationException($"Поле '{fieldName}' должно быть GUID или null.");
    }

    private static int RequireInt(JsonElement data, string fieldName)
    {
        if (!data.TryGetProperty(fieldName, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            throw new InvalidOperationException($"Поле '{fieldName}' обязательно.");
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
        {
            return number;
        }

        if (value.ValueKind == JsonValueKind.String && int.TryParse(value.GetString(), out number))
        {
            return number;
        }

        throw new InvalidOperationException($"Поле '{fieldName}' должно быть числом.");
    }

    private static int? OptionalInt(JsonElement data, string fieldName)
    {
        if (!data.TryGetProperty(fieldName, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
        {
            return number;
        }

        if (value.ValueKind == JsonValueKind.String)
        {
            var text = value.GetString();
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            if (int.TryParse(text, out number))
            {
                return number;
            }
        }

        throw new InvalidOperationException($"Поле '{fieldName}' должно быть числом или null.");
    }

    private static IReadOnlyCollection<Guid> OptionalGuidArray(JsonElement data, string fieldName)
    {
        if (!data.TryGetProperty(fieldName, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
        {
            return [];
        }

        if (value.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidOperationException($"Поле '{fieldName}' должно быть массивом GUID.");
        }

        var result = new HashSet<Guid>();

        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String && Guid.TryParse(item.GetString(), out var guid))
            {
                result.Add(guid);
                continue;
            }

            throw new InvalidOperationException($"Поле '{fieldName}' содержит некорректный GUID.");
        }

        return result.ToArray();
    }

    private sealed record EntityMutationResult(Guid Id, string Name);
    private sealed record AuditEntityRef(Guid Id, string Name);
}

