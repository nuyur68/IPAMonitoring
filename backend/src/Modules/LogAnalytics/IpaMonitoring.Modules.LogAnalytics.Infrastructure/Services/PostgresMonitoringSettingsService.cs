using Dapper;
using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;
using IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;
using Npgsql;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Services;

public sealed class PostgresMonitoringSettingsService(NpgsqlDataSource ipamDataSource) : IMonitoringSettingsService
{
    public async Task<IReadOnlyDictionary<Guid, MonitoringDeviceSettingDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = await ipamDataSource.OpenConnectionAsync(cancellationToken);
        await EnsureObjectsAsync(connection, cancellationToken);

        var rows = await connection.QueryAsync<MonitoringDeviceSettingDto>(new CommandDefinition(
            """
            SELECT
                device_id AS "DeviceId",
                monitoring_enabled AS "MonitoringEnabled",
                snmp_enabled AS "SnmpEnabled",
                snmp_version AS "SnmpVersion",
                snmp_host AS "SnmpHost",
                snmp_port AS "SnmpPort",
                snmp_community AS "SnmpCommunity",
                updated_at AS "UpdatedAt"
            FROM logs.monitoring_device_settings;
            """,
            cancellationToken: cancellationToken));

        return rows.ToDictionary(item => item.DeviceId, item => item);
    }

    public async Task<MonitoringDeviceSettingDto> GetByDeviceAsync(Guid deviceId, CancellationToken cancellationToken = default)
    {
        await using var connection = await ipamDataSource.OpenConnectionAsync(cancellationToken);
        await EnsureObjectsAsync(connection, cancellationToken);

        var row = await connection.QueryFirstOrDefaultAsync<MonitoringDeviceSettingDto>(new CommandDefinition(
            """
            SELECT
                device_id AS "DeviceId",
                monitoring_enabled AS "MonitoringEnabled",
                snmp_enabled AS "SnmpEnabled",
                snmp_version AS "SnmpVersion",
                snmp_host AS "SnmpHost",
                snmp_port AS "SnmpPort",
                snmp_community AS "SnmpCommunity",
                updated_at AS "UpdatedAt"
            FROM logs.monitoring_device_settings
            WHERE device_id = @DeviceId
            LIMIT 1;
            """,
            new { DeviceId = deviceId },
            cancellationToken: cancellationToken));

        return row ?? new MonitoringDeviceSettingDto(
            deviceId,
            MonitoringEnabled: true,
            SnmpEnabled: false,
            SnmpVersion: "2c",
            SnmpHost: null,
            SnmpPort: 161,
            SnmpCommunity: null,
            UpdatedAt: DateTimeOffset.UtcNow);
    }

    public async Task<MonitoringDeviceSettingDto> UpsertAsync(
        Guid deviceId,
        MonitoringDeviceSettingUpsertDto payload,
        CancellationToken cancellationToken = default)
    {
        var normalizedVersion = string.IsNullOrWhiteSpace(payload.SnmpVersion) ? "2c" : payload.SnmpVersion.Trim();
        var normalizedHost = string.IsNullOrWhiteSpace(payload.SnmpHost) ? null : payload.SnmpHost.Trim();
        var normalizedCommunity = string.IsNullOrWhiteSpace(payload.SnmpCommunity) ? null : payload.SnmpCommunity.Trim();
        var normalizedPort = payload.SnmpPort.GetValueOrDefault(161);
        if (normalizedPort <= 0 || normalizedPort > 65535)
        {
            throw new InvalidOperationException("SNMP порт должен быть в диапазоне 1..65535.");
        }

        await using var connection = await ipamDataSource.OpenConnectionAsync(cancellationToken);
        await EnsureObjectsAsync(connection, cancellationToken);

        var updated = await connection.QuerySingleAsync<MonitoringDeviceSettingDto>(new CommandDefinition(
            """
            INSERT INTO logs.monitoring_device_settings (
                device_id,
                monitoring_enabled,
                snmp_enabled,
                snmp_version,
                snmp_host,
                snmp_port,
                snmp_community,
                updated_at
            )
            VALUES (
                @DeviceId,
                @MonitoringEnabled,
                @SnmpEnabled,
                @SnmpVersion,
                @SnmpHost,
                @SnmpPort,
                @SnmpCommunity,
                NOW()
            )
            ON CONFLICT (device_id)
            DO UPDATE SET
                monitoring_enabled = EXCLUDED.monitoring_enabled,
                snmp_enabled = EXCLUDED.snmp_enabled,
                snmp_version = EXCLUDED.snmp_version,
                snmp_host = EXCLUDED.snmp_host,
                snmp_port = EXCLUDED.snmp_port,
                snmp_community = EXCLUDED.snmp_community,
                updated_at = NOW()
            RETURNING
                device_id AS "DeviceId",
                monitoring_enabled AS "MonitoringEnabled",
                snmp_enabled AS "SnmpEnabled",
                snmp_version AS "SnmpVersion",
                snmp_host AS "SnmpHost",
                snmp_port AS "SnmpPort",
                snmp_community AS "SnmpCommunity",
                updated_at AS "UpdatedAt";
            """,
            new
            {
                DeviceId = deviceId,
                payload.MonitoringEnabled,
                payload.SnmpEnabled,
                SnmpVersion = normalizedVersion,
                SnmpHost = normalizedHost,
                SnmpPort = normalizedPort,
                SnmpCommunity = normalizedCommunity
            },
            cancellationToken: cancellationToken));

        return updated;
    }

    private static Task EnsureObjectsAsync(NpgsqlConnection connection, CancellationToken cancellationToken)
    {
        return connection.ExecuteAsync(new CommandDefinition(
            """
            CREATE SCHEMA IF NOT EXISTS logs;

            CREATE TABLE IF NOT EXISTS logs.monitoring_device_settings (
                device_id UUID PRIMARY KEY,
                monitoring_enabled BOOLEAN NOT NULL DEFAULT TRUE,
                snmp_enabled BOOLEAN NOT NULL DEFAULT FALSE,
                snmp_version TEXT NOT NULL DEFAULT '2c',
                snmp_host TEXT NULL,
                snmp_port INTEGER NOT NULL DEFAULT 161,
                snmp_community TEXT NULL,
                updated_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );
            """,
            cancellationToken: cancellationToken));
    }
}
