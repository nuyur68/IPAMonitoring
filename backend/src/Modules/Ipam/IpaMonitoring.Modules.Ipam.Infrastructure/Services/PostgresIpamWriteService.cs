using System.Text.Json;
using Dapper;
using IpaMonitoring.Modules.Ipam.Application.Interfaces;
using Microsoft.Extensions.Caching.Distributed;
using Npgsql;

namespace IpaMonitoring.Modules.Ipam.Infrastructure.Services;

public sealed partial class PostgresIpamWriteService(
    NpgsqlDataSource dataSource,
    IDistributedCache distributedCache) : IIpamWriteService
{
    private static readonly string[] DeviceCategories = ["Коммутатор", "FW", "Маршрутизатор", "VPN-шлюз"];
    private static readonly string[] InterfaceTypes = ["uplink", "lan", "wan", "trunk", "vpn"];
    private static readonly string[] CableTypes = ["Оптика", "Медь", "Виртуальный"];
    private static readonly string[] VpnTypes = ["IPsec", "WireGuard", "GRE", "OpenVPN", "L2TP"];
    private static readonly string[] CorporateVpnTypes = ["SSL VPN", "OpenVPN", "AnyConnect", "IKEv2"];
    private static readonly string[] VmStatuses = ["running", "stopped", "suspended"];

    private static readonly IReadOnlyDictionary<string, string> ResourceTables = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["regions"] = "ipam.regions",
        ["datacenters"] = "ipam.datacenters",
        ["racks"] = "ipam.racks",
        ["devices"] = "ipam.devices",
        ["cables"] = "ipam.cables",
        ["interfaces"] = "ipam.interfaces",
        ["prefixes"] = "ipam.prefixes",
        ["ipAddresses"] = "ipam.ip_addresses",
        ["vlans"] = "ipam.vlans",
        ["vpnTunnels"] = "ipam.vpn_tunnels",
        ["corporateVpns"] = "ipam.corporate_vpns",
        ["virtualMachines"] = "ipam.virtual_machines"
    };

    private static readonly IReadOnlyDictionary<string, string> ResourceNameExpressions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["regions"] = "name",
        ["datacenters"] = "name",
        ["racks"] = "name",
        ["devices"] = "name",
        ["cables"] = "name",
        ["interfaces"] = "name",
        ["prefixes"] = "cidr",
        ["ipAddresses"] = "address",
        ["vlans"] = "name || ' (#' || vlan_number || ')'",
        ["vpnTunnels"] = "name",
        ["corporateVpns"] = "name",
        ["virtualMachines"] = "name"
    };

    public async Task<int> BulkDeleteAsync(
        string resource,
        IReadOnlyCollection<Guid> ids,
        string actorLogin,
        string actorFullName,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return 0;
        }

        if (!ResourceTables.TryGetValue(resource, out var tableName))
        {
            throw new InvalidOperationException($"Unsupported IPAM resource '{resource}'.");
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var entitiesForAudit = await GetEntitiesForAuditAsync(connection, transaction, resource, ids, cancellationToken);

            var sql = $"DELETE FROM {tableName} WHERE id = ANY(@Ids);";
            var command = new CommandDefinition(
                sql,
                new { Ids = ids.ToArray() },
                transaction,
                cancellationToken: cancellationToken);

            var deleted = await connection.ExecuteAsync(command);

            foreach (var entity in entitiesForAudit)
            {
                await WriteAuditEntryAsync(
                    connection,
                    transaction,
                    actorLogin,
                    actorFullName,
                    action: "deleted",
                    resource,
                    entity.Id,
                    entity.Name,
                    cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            await InvalidateSnapshotAsync(cancellationToken);
            return deleted;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<Guid?> QuickAddAsync(
        string resource,
        string actorLogin,
        string actorFullName,
        CancellationToken cancellationToken = default)
    {
        if (!ResourceTables.ContainsKey(resource))
        {
            throw new InvalidOperationException($"Unsupported IPAM resource '{resource}'.");
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        Guid? createdId;

        try
        {
            createdId = resource switch
            {
                "regions" => await InsertRegionAsync(connection, transaction, cancellationToken),
                "datacenters" => await InsertDatacenterAsync(connection, transaction, cancellationToken),
                "racks" => await InsertRackAsync(connection, transaction, cancellationToken),
                "devices" => await InsertDeviceAsync(connection, transaction, cancellationToken),
                "interfaces" => await InsertInterfaceAsync(connection, transaction, cancellationToken),
                "cables" => await InsertCableAsync(connection, transaction, cancellationToken),
                "prefixes" => await InsertPrefixAsync(connection, transaction, cancellationToken),
                "ipAddresses" => await InsertIpAddressAsync(connection, transaction, cancellationToken),
                "vlans" => await InsertVlanAsync(connection, transaction, cancellationToken),
                "vpnTunnels" => await InsertVpnTunnelAsync(connection, transaction, cancellationToken),
                "corporateVpns" => await InsertCorporateVpnAsync(connection, transaction, cancellationToken),
                "virtualMachines" => await InsertVirtualMachineAsync(connection, transaction, cancellationToken),
                _ => throw new InvalidOperationException($"Unsupported IPAM resource '{resource}'.")
            };

            if (createdId is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return null;
            }

            var createdName = await LoadEntityNameByIdAsync(
                connection,
                transaction,
                resource,
                createdId.Value,
                cancellationToken) ?? createdId.Value.ToString();

            await WriteAuditEntryAsync(
                connection,
                transaction,
                actorLogin,
                actorFullName,
                action: "added",
                resource,
                createdId.Value,
                createdName,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        await InvalidateSnapshotAsync(cancellationToken);

        return createdId;
    }

    public async Task<bool> AssignDeviceToRackAsync(
        Guid rackId,
        Guid deviceId,
        int unitStart,
        int unitSize,
        string actorLogin,
        string actorFullName,
        CancellationToken cancellationToken = default)
    {
        if (unitStart <= 0 || unitSize <= 0)
        {
            return false;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var rackContext = await GetRackContextAsync(connection, transaction, rackId, cancellationToken);
        if (rackContext is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        if (unitStart + unitSize - 1 > rackContext.UnitCount)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        var occupied = await connection.QuerySingleAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM ipam.devices d
            WHERE d.rack_id = @RackId
              AND d.id <> @DeviceId
              AND d.rack_unit_start IS NOT NULL
              AND d.rack_unit_start <= (@UnitStart + @UnitSize - 1)
              AND (d.rack_unit_start + d.rack_unit_size - 1) >= @UnitStart;
            """,
            new
            {
                RackId = rackId,
                DeviceId = deviceId,
                UnitStart = unitStart,
                UnitSize = unitSize
            },
            transaction,
            cancellationToken: cancellationToken));

        if (occupied > 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        var updated = await connection.ExecuteAsync(new CommandDefinition(
            """
            UPDATE ipam.devices
            SET region_id = @RegionId,
                datacenter_id = @DatacenterId,
                rack_id = @RackId,
                rack_unit_start = @UnitStart,
                rack_unit_size = @UnitSize
            WHERE id = @DeviceId;
            """,
            new
            {
                RegionId = rackContext.RegionId,
                DatacenterId = rackContext.DatacenterId,
                RackId = rackId,
                DeviceId = deviceId,
                UnitStart = unitStart,
                UnitSize = unitSize
            },
            transaction,
            cancellationToken: cancellationToken));

        if (updated == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        var deviceName = await connection.QuerySingleOrDefaultAsync<string?>(new CommandDefinition(
            "SELECT name FROM ipam.devices WHERE id = @DeviceId;",
            new { DeviceId = deviceId },
            transaction,
            cancellationToken: cancellationToken));

        await WriteAuditEntryAsync(
            connection,
            transaction,
            actorLogin,
            actorFullName,
            action: "updated",
            resource: "devices",
            deviceId,
            deviceName ?? "Устройство",
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        await InvalidateSnapshotAsync(cancellationToken);

        return true;
    }

    public async Task<Guid?> CreateDeviceInRackAsync(
        Guid rackId,
        string name,
        string category,
        int unitStart,
        int unitSize,
        string actorLogin,
        string actorFullName,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(category) || unitStart <= 0 || unitSize <= 0)
        {
            return null;
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        var rackContext = await GetRackContextAsync(connection, transaction, rackId, cancellationToken);
        if (rackContext is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }

        if (unitStart + unitSize - 1 > rackContext.UnitCount)
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }

        var occupied = await connection.QuerySingleAsync<int>(new CommandDefinition(
            """
            SELECT COUNT(1)
            FROM ipam.devices d
            WHERE d.rack_id = @RackId
              AND d.rack_unit_start IS NOT NULL
              AND d.rack_unit_start <= (@UnitStart + @UnitSize - 1)
              AND (d.rack_unit_start + d.rack_unit_size - 1) >= @UnitStart;
            """,
            new
            {
                RackId = rackId,
                UnitStart = unitStart,
                UnitSize = unitSize
            },
            transaction,
            cancellationToken: cancellationToken));

        if (occupied > 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }

        var id = Guid.NewGuid();
        var inserted = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.devices (id, region_id, datacenter_id, rack_id, rack_unit_start, rack_unit_size, name, category, description)
            VALUES (@Id, @RegionId, @DatacenterId, @RackId, @UnitStart, @UnitSize, @Name, @Category, @Description)
            ON CONFLICT (name) DO NOTHING;
            """,
            new
            {
                Id = id,
                RegionId = rackContext.RegionId,
                DatacenterId = rackContext.DatacenterId,
                RackId = rackId,
                UnitStart = unitStart,
                UnitSize = unitSize,
                Name = name.Trim(),
                Category = category.Trim(),
                Description = "Создано из визуализации стойки"
            },
            transaction,
            cancellationToken: cancellationToken));

        if (inserted == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }

        await WriteAuditEntryAsync(
            connection,
            transaction,
            actorLogin,
            actorFullName,
            action: "added",
            resource: "devices",
            id,
            name.Trim(),
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        await InvalidateSnapshotAsync(cancellationToken);

        return id;
    }

    public async Task<Guid?> CreateEntityAsync(
        string resource,
        JsonElement data,
        string actorLogin,
        string actorFullName,
        CancellationToken cancellationToken = default)
    {
        if (!ResourceTables.ContainsKey(resource))
        {
            throw new InvalidOperationException($"Unsupported IPAM resource '{resource}'.");
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var created = await CreateEntityInternalAsync(connection, transaction, resource, data, cancellationToken);
            if (created is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return null;
            }

            await WriteAuditEntryAsync(
                connection,
                transaction,
                actorLogin,
                actorFullName,
                action: "added",
                resource,
                created.Id,
                created.Name,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            await InvalidateSnapshotAsync(cancellationToken);

            return created.Id;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<bool> UpdateEntityAsync(
        string resource,
        Guid id,
        JsonElement data,
        string actorLogin,
        string actorFullName,
        CancellationToken cancellationToken = default)
    {
        if (!ResourceTables.ContainsKey(resource))
        {
            throw new InvalidOperationException($"Unsupported IPAM resource '{resource}'.");
        }

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var updatedName = await UpdateEntityInternalAsync(connection, transaction, resource, id, data, cancellationToken);
            if (updatedName is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return false;
            }

            await WriteAuditEntryAsync(
                connection,
                transaction,
                actorLogin,
                actorFullName,
                action: "updated",
                resource,
                id,
                updatedName,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            await InvalidateSnapshotAsync(cancellationToken);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static Task<EntityMutationResult?> CreateEntityInternalAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string resource,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        return resource switch
        {
            "regions" => CreateRegionAsync(connection, transaction, data, cancellationToken),
            "datacenters" => CreateDatacenterAsync(connection, transaction, data, cancellationToken),
            "racks" => CreateRackAsync(connection, transaction, data, cancellationToken),
            "devices" => CreateDeviceAsync(connection, transaction, data, cancellationToken),
            "interfaces" => CreateInterfaceAsync(connection, transaction, data, cancellationToken),
            "cables" => CreateCableAsync(connection, transaction, data, cancellationToken),
            "prefixes" => CreatePrefixAsync(connection, transaction, data, cancellationToken),
            "ipAddresses" => CreateIpAddressAsync(connection, transaction, data, cancellationToken),
            "vlans" => CreateVlanAsync(connection, transaction, data, cancellationToken),
            "vpnTunnels" => CreateVpnTunnelAsync(connection, transaction, data, cancellationToken),
            "corporateVpns" => CreateCorporateVpnAsync(connection, transaction, data, cancellationToken),
            "virtualMachines" => CreateVirtualMachineAsync(connection, transaction, data, cancellationToken),
            _ => Task.FromResult<EntityMutationResult?>(null)
        };
    }

    private static Task<string?> UpdateEntityInternalAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string resource,
        Guid id,
        JsonElement data,
        CancellationToken cancellationToken)
    {
        return resource switch
        {
            "regions" => UpdateRegionAsync(connection, transaction, id, data, cancellationToken),
            "datacenters" => UpdateDatacenterAsync(connection, transaction, id, data, cancellationToken),
            "racks" => UpdateRackAsync(connection, transaction, id, data, cancellationToken),
            "devices" => UpdateDeviceAsync(connection, transaction, id, data, cancellationToken),
            "interfaces" => UpdateInterfaceAsync(connection, transaction, id, data, cancellationToken),
            "cables" => UpdateCableAsync(connection, transaction, id, data, cancellationToken),
            "prefixes" => UpdatePrefixAsync(connection, transaction, id, data, cancellationToken),
            "ipAddresses" => UpdateIpAddressAsync(connection, transaction, id, data, cancellationToken),
            "vlans" => UpdateVlanAsync(connection, transaction, id, data, cancellationToken),
            "vpnTunnels" => UpdateVpnTunnelAsync(connection, transaction, id, data, cancellationToken),
            "corporateVpns" => UpdateCorporateVpnAsync(connection, transaction, id, data, cancellationToken),
            "virtualMachines" => UpdateVirtualMachineAsync(connection, transaction, id, data, cancellationToken),
            _ => Task.FromResult<string?>(null)
        };
    }

    private static async Task<Guid?> InsertRegionAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var suffix = UniqueSuffix();

        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.regions (id, name, description)
            VALUES (@Id, @Name, @Description)
            ON CONFLICT (name) DO NOTHING;
            """,
            new
            {
                Id = id,
                Name = $"Регион-{suffix}",
                Description = $"Автосозданный регион {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC"
            },
            transaction,
            cancellationToken: cancellationToken));

        return affected > 0 ? id : null;
    }

    private static async Task<Guid?> InsertDatacenterAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var regionId = await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(
            "SELECT id FROM ipam.regions ORDER BY random() LIMIT 1;",
            transaction: transaction,
            cancellationToken: cancellationToken));

        if (regionId is null)
        {
            return null;
        }

        var id = Guid.NewGuid();
        var suffix = UniqueSuffix();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.datacenters (id, region_id, name, address, description)
            VALUES (@Id, @RegionId, @Name, @Address, @Description)
            ON CONFLICT (region_id, name) DO NOTHING;
            """,
            new
            {
                Id = id,
                RegionId = regionId.Value,
                Name = $"DC-{suffix}",
                Address = $"Авто-адрес {Random.Shared.Next(1, 200)}, линия {Random.Shared.Next(1, 40)}",
                Description = "Автосозданный ЦОД"
            },
            transaction,
            cancellationToken: cancellationToken));

        return affected > 0 ? id : null;
    }

    private static async Task<Guid?> InsertRackAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var datacenter = await connection.QuerySingleOrDefaultAsync<DatacenterRef>(new CommandDefinition(
            """
            SELECT d.id, d.region_id AS RegionId, d.name
            FROM ipam.datacenters d
            ORDER BY random()
            LIMIT 1;
            """,
            transaction: transaction,
            cancellationToken: cancellationToken));

        if (datacenter is null)
        {
            return null;
        }

        var id = Guid.NewGuid();
        var suffix = UniqueSuffix();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.racks (id, region_id, datacenter_id, name, identifier, unit_count, description)
            VALUES (@Id, @RegionId, @DatacenterId, @Name, @Identifier, @UnitCount, @Description)
            ON CONFLICT (datacenter_id, identifier) DO NOTHING;
            """,
            new
            {
                Id = id,
                datacenter.RegionId,
                DatacenterId = datacenter.Id,
                Name = $"Стойка-{suffix}",
                Identifier = $"{datacenter.Name}-AUTO-{Random.Shared.Next(1, 999):000}",
                UnitCount = Random.Shared.Next(20, 49),
                Description = "Автосозданная стойка"
            },
            transaction,
            cancellationToken: cancellationToken));

        return affected > 0 ? id : null;
    }

    private static async Task<Guid?> InsertDeviceAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var rack = await connection.QuerySingleOrDefaultAsync<RackRef>(new CommandDefinition(
            """
            SELECT r.id, r.region_id AS RegionId, r.datacenter_id AS DatacenterId
            FROM ipam.racks r
            ORDER BY random()
            LIMIT 1;
            """,
            transaction: transaction,
            cancellationToken: cancellationToken));

        if (rack is null)
        {
            var datacenter = await connection.QuerySingleOrDefaultAsync<DatacenterRef>(new CommandDefinition(
                """
                SELECT d.id, d.region_id AS RegionId, d.name
                FROM ipam.datacenters d
                ORDER BY random()
                LIMIT 1;
                """,
                transaction: transaction,
                cancellationToken: cancellationToken));

            if (datacenter is null)
            {
                return null;
            }

            rack = new RackRef(Guid.Empty, datacenter.RegionId, datacenter.Id);
        }

        var id = Guid.NewGuid();
        var suffix = UniqueSuffix();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.devices (id, region_id, datacenter_id, rack_id, rack_unit_start, rack_unit_size, name, category, description)
            VALUES (@Id, @RegionId, @DatacenterId, @RackId, @RackUnitStart, @RackUnitSize, @Name, @Category, @Description)
            ON CONFLICT (name) DO NOTHING;
            """,
            new
            {
                Id = id,
                rack.RegionId,
                rack.DatacenterId,
                RackId = rack.Id == Guid.Empty ? (Guid?)null : rack.Id,
                RackUnitStart = rack.Id == Guid.Empty ? (int?)null : Random.Shared.Next(1, 30),
                RackUnitSize = Random.Shared.Next(1, 4),
                Name = $"device-{suffix.ToLowerInvariant()}",
                Category = DeviceCategories[Random.Shared.Next(DeviceCategories.Length)],
                Description = "Автосозданное устройство"
            },
            transaction,
            cancellationToken: cancellationToken));

        return affected > 0 ? id : null;
    }

    private static async Task<Guid?> InsertInterfaceAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var device = await connection.QuerySingleOrDefaultAsync<DeviceRef>(new CommandDefinition(
            """
            SELECT d.id, d.name
            FROM ipam.devices d
            ORDER BY random()
            LIMIT 1;
            """,
            transaction: transaction,
            cancellationToken: cancellationToken));

        if (device is null)
        {
            return null;
        }

        var id = Guid.NewGuid();
        var suffix = UniqueSuffix();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.interfaces (id, device_id, name, interface_type, description)
            VALUES (@Id, @DeviceId, @Name, @InterfaceType, @Description)
            ON CONFLICT (device_id, name) DO NOTHING;
            """,
            new
            {
                Id = id,
                DeviceId = device.Id,
                Name = $"if-{suffix.ToLowerInvariant()}",
                InterfaceType = InterfaceTypes[Random.Shared.Next(InterfaceTypes.Length)],
                Description = $"Автосозданный интерфейс устройства {device.Name}"
            },
            transaction,
            cancellationToken: cancellationToken));

        return affected > 0 ? id : null;
    }

    private static async Task<Guid?> InsertCableAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var interfaceRef = await connection.QuerySingleOrDefaultAsync<InterfaceRef>(new CommandDefinition(
            """
            SELECT i.id, i.device_id AS DeviceId, i.name
            FROM ipam.interfaces i
            LEFT JOIN ipam.cables c ON c.interface_id = i.id
            WHERE c.interface_id IS NULL
            ORDER BY random()
            LIMIT 1;
            """,
            transaction: transaction,
            cancellationToken: cancellationToken));

        var deviceId = interfaceRef?.DeviceId ?? await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(
            "SELECT id FROM ipam.devices ORDER BY random() LIMIT 1;",
            transaction: transaction,
            cancellationToken: cancellationToken));

        if (deviceId is null)
        {
            return null;
        }

        var id = Guid.NewGuid();
        var suffix = UniqueSuffix();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.cables (id, device_id, interface_id, name, cable_type, note)
            VALUES (@Id, @DeviceId, @InterfaceId, @Name, @CableType, @Note)
            ON CONFLICT (name) DO NOTHING;
            """,
            new
            {
                Id = id,
                DeviceId = deviceId.Value,
                InterfaceId = interfaceRef?.Id,
                Name = $"CBL-{suffix}",
                CableType = CableTypes[Random.Shared.Next(CableTypes.Length)],
                Note = "Автосозданное соединение"
            },
            transaction,
            cancellationToken: cancellationToken));

        return affected > 0 ? id : null;
    }

    private static async Task<Guid?> InsertPrefixAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var datacenter = await connection.QuerySingleOrDefaultAsync<DatacenterRef>(new CommandDefinition(
            """
            SELECT d.id, d.region_id AS RegionId, d.name
            FROM ipam.datacenters d
            ORDER BY random()
            LIMIT 1;
            """,
            transaction: transaction,
            cancellationToken: cancellationToken));

        if (datacenter is null)
        {
            return null;
        }

        for (var attempt = 0; attempt < 8; attempt++)
        {
            var id = Guid.NewGuid();
            var cidr = $"10.{Random.Shared.Next(1, 223)}.{Random.Shared.Next(0, 255)}.0/24";

            var affected = await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO ipam.prefixes (id, cidr, region_id, datacenter_id, description)
                VALUES (@Id, @Cidr, @RegionId, @DatacenterId, @Description)
                ON CONFLICT (cidr, datacenter_id) DO NOTHING;
                """,
                new
                {
                    Id = id,
                    Cidr = cidr,
                    datacenter.RegionId,
                    DatacenterId = datacenter.Id,
                    Description = "Автосозданный префикс"
                },
                transaction,
                cancellationToken: cancellationToken));

            if (affected > 0)
            {
                return id;
            }
        }

        return null;
    }

    private static async Task<Guid?> InsertIpAddressAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var prefix = await connection.QuerySingleOrDefaultAsync<PrefixRef>(new CommandDefinition(
            """
            SELECT p.id, p.cidr
            FROM ipam.prefixes p
            ORDER BY random()
            LIMIT 1;
            """,
            transaction: transaction,
            cancellationToken: cancellationToken));

        if (prefix is null)
        {
            return null;
        }

        for (var attempt = 0; attempt < 8; attempt++)
        {
            var id = Guid.NewGuid();
            var host = Random.Shared.Next(10, 230);
            var address = BuildAddress(prefix.Cidr, host);
            var suffix = Guid.NewGuid().ToString("N")[..6];
            var affected = await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO ipam.ip_addresses (id, prefix_id, address, dns_name, vrf, service, description)
                VALUES (@Id, @PrefixId, @Address, @DnsName, @Vrf, @Service, @Description)
                ON CONFLICT (address, prefix_id) DO NOTHING;
                """,
                new
                {
                    Id = id,
                    PrefixId = prefix.Id,
                    Address = address,
                    DnsName = $"host-{suffix}",
                    Vrf = "Global",
                    Service = "Auto",
                    Description = "Автосозданный IP-адрес"
                },
                transaction,
                cancellationToken: cancellationToken));

            if (affected > 0)
            {
                return id;
            }
        }

        return null;
    }

    private static async Task<Guid?> InsertVlanAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var datacenter = await connection.QuerySingleOrDefaultAsync<DatacenterRef>(new CommandDefinition(
            """
            SELECT d.id, d.region_id AS RegionId, d.name
            FROM ipam.datacenters d
            ORDER BY random()
            LIMIT 1;
            """,
            transaction: transaction,
            cancellationToken: cancellationToken));

        if (datacenter is null)
        {
            return null;
        }

        var prefixId = await connection.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(
            """
            SELECT p.id
            FROM ipam.prefixes p
            WHERE p.datacenter_id = @DatacenterId
            ORDER BY random()
            LIMIT 1;
            """,
            new { DatacenterId = datacenter.Id },
            transaction,
            cancellationToken: cancellationToken));

        for (var attempt = 0; attempt < 8; attempt++)
        {
            var id = Guid.NewGuid();
            var number = Random.Shared.Next(2, 4095);
            var affected = await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO ipam.vlans (id, vlan_number, name, region_id, datacenter_id, prefix_id, description)
                VALUES (@Id, @Number, @Name, @RegionId, @DatacenterId, @PrefixId, @Description)
                ON CONFLICT (vlan_number, datacenter_id) DO NOTHING;
                """,
                new
                {
                    Id = id,
                    Number = number,
                    Name = $"VLAN-{number}",
                    datacenter.RegionId,
                    DatacenterId = datacenter.Id,
                    PrefixId = prefixId,
                    Description = "Автосозданный VLAN"
                },
                transaction,
                cancellationToken: cancellationToken));

            if (affected > 0)
            {
                return id;
            }
        }

        return null;
    }

    private static async Task<Guid?> InsertVpnTunnelAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var device = await connection.QuerySingleOrDefaultAsync<DeviceWithDcRef>(new CommandDefinition(
            """
            SELECT d.id, d.datacenter_id AS DatacenterId, d.name
            FROM ipam.devices d
            ORDER BY random()
            LIMIT 1;
            """,
            transaction: transaction,
            cancellationToken: cancellationToken));

        if (device is null)
        {
            return null;
        }

        var id = Guid.NewGuid();
        var suffix = UniqueSuffix();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.vpn_tunnels (id, name, datacenter_id, device_id, vpn_type, description)
            VALUES (@Id, @Name, @DatacenterId, @DeviceId, @VpnType, @Description)
            ON CONFLICT (name) DO NOTHING;
            """,
            new
            {
                Id = id,
                Name = $"Tunnel-{suffix}",
                device.DatacenterId,
                DeviceId = device.Id,
                VpnType = VpnTypes[Random.Shared.Next(VpnTypes.Length)],
                Description = $"Автосозданный туннель для {device.Name}"
            },
            transaction,
            cancellationToken: cancellationToken));

        return affected > 0 ? id : null;
    }

    private static async Task<Guid?> InsertCorporateVpnAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        var suffix = UniqueSuffix();
        var vpnType = CorporateVpnTypes[Random.Shared.Next(CorporateVpnTypes.Length)];

        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.corporate_vpns (id, name, vpn_type, description)
            VALUES (@Id, @Name, @VpnType, @Description)
            ON CONFLICT (name) DO NOTHING;
            """,
            new
            {
                Id = id,
                Name = $"CorpVPN-{suffix}",
                VpnType = vpnType,
                Description = "Автосозданный контур корпоративного VPN"
            },
            transaction,
            cancellationToken: cancellationToken));

        if (affected == 0)
        {
            return null;
        }

        var deviceIds = await connection.QueryAsync<Guid>(new CommandDefinition(
            """
            SELECT d.id
            FROM ipam.devices d
            ORDER BY random()
            LIMIT 2;
            """,
            transaction: transaction,
            cancellationToken: cancellationToken));

        foreach (var deviceId in deviceIds)
        {
            await connection.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO ipam.corporate_vpn_devices (corporate_vpn_id, device_id)
                VALUES (@CorporateVpnId, @DeviceId)
                ON CONFLICT DO NOTHING;
                """,
                new { CorporateVpnId = id, DeviceId = deviceId },
                transaction,
                cancellationToken: cancellationToken));
        }

        return id;
    }

    private static async Task<Guid?> InsertVirtualMachineAsync(NpgsqlConnection connection, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        var datacenter = await connection.QuerySingleOrDefaultAsync<DatacenterRef>(new CommandDefinition(
            """
            SELECT d.id, d.region_id AS RegionId, d.name
            FROM ipam.datacenters d
            ORDER BY random()
            LIMIT 1;
            """,
            transaction: transaction,
            cancellationToken: cancellationToken));

        if (datacenter is null)
        {
            return null;
        }

        var primaryIp = await connection.QuerySingleOrDefaultAsync<string?>(new CommandDefinition(
            """
            SELECT ip.address
            FROM ipam.ip_addresses ip
            JOIN ipam.prefixes p ON p.id = ip.prefix_id
            WHERE p.datacenter_id = @DatacenterId
            ORDER BY random()
            LIMIT 1;
            """,
            new { DatacenterId = datacenter.Id },
            transaction: transaction,
            cancellationToken: cancellationToken));

        var id = Guid.NewGuid();
        var suffix = UniqueSuffix();
        var affected = await connection.ExecuteAsync(new CommandDefinition(
            """
            INSERT INTO ipam.virtual_machines (id, name, region_id, datacenter_id, cluster_name, primary_ip_address, cpu, memory_gb, status, description)
            VALUES (@Id, @Name, @RegionId, @DatacenterId, @ClusterName, @PrimaryIpAddress, @Cpu, @MemoryGb, @Status, @Description)
            ON CONFLICT (name) DO NOTHING;
            """,
            new
            {
                Id = id,
                datacenter.RegionId,
                DatacenterId = datacenter.Id,
                Name = $"vm-{suffix.ToLowerInvariant()}",
                ClusterName = $"cluster-{Random.Shared.Next(1, 8)}",
                PrimaryIpAddress = primaryIp,
                Cpu = Random.Shared.Next(2, 17),
                MemoryGb = Random.Shared.Next(4, 65),
                Status = VmStatuses[Random.Shared.Next(VmStatuses.Length)],
                Description = "Автосозданная VM"
            },
            transaction,
            cancellationToken: cancellationToken));

        return affected > 0 ? id : null;
    }

    private static string BuildAddress(string prefix, int host)
    {
        var cidrPart = prefix.Split('/', 2, StringSplitOptions.TrimEntries)[0];
        var octets = cidrPart.Split('.', StringSplitOptions.TrimEntries);

        if (octets.Length == 4 && int.TryParse(octets[0], out _) && int.TryParse(octets[1], out _) && int.TryParse(octets[2], out _))
        {
            return $"{octets[0]}.{octets[1]}.{octets[2]}.{host}";
        }

        return $"10.{Random.Shared.Next(1, 223)}.{Random.Shared.Next(0, 255)}.{host}";
    }

    private static string UniqueSuffix()
    {
        var stamp = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var tail = Guid.NewGuid().ToString("N")[..6];
        return $"{stamp}-{tail}";
    }

    private static Task<RackContext?> GetRackContextAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        Guid rackId,
        CancellationToken cancellationToken)
    {
        return connection.QuerySingleOrDefaultAsync<RackContext>(new CommandDefinition(
            """
            SELECT r.region_id AS RegionId, r.datacenter_id AS DatacenterId, r.unit_count AS UnitCount
            FROM ipam.racks r
            WHERE r.id = @RackId;
            """,
            new { RackId = rackId },
            transaction,
            cancellationToken: cancellationToken));
    }

    private async Task InvalidateSnapshotAsync(CancellationToken cancellationToken)
    {
        await distributedCache.RemoveAsync("ipam:snapshot:v2", cancellationToken);
    }

    private sealed record DatacenterRef(Guid Id, Guid RegionId, string Name);
    private sealed record RackRef(Guid Id, Guid RegionId, Guid DatacenterId);
    private sealed record DeviceRef(Guid Id, string Name);
    private sealed record DeviceWithDcRef(Guid Id, Guid DatacenterId, string Name);
    private sealed record InterfaceRef(Guid Id, Guid DeviceId, string Name);
    private sealed record PrefixRef(Guid Id, string Cidr);
    private sealed record RackContext(Guid RegionId, Guid DatacenterId, int UnitCount);
}

