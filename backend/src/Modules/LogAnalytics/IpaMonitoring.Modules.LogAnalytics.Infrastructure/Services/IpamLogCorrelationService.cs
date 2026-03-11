using System.Text.Json;
using System.Text.RegularExpressions;
using Dapper;
using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;
using IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;
using Microsoft.Extensions.Caching.Distributed;
using Npgsql;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Services;

public sealed class IpamLogCorrelationService(
    NpgsqlDataSource ipamDataSource,
    IDistributedCache distributedCache) : ILogCorrelationService
{
    private static readonly Regex IpRegex = new(
        @"\b(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d)\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<LogCorrelationDto> CorrelateAsync(
        string source,
        string message,
        string? hostname,
        string? sourceIp,
        IReadOnlyDictionary<string, string> tags,
        CancellationToken cancellationToken = default)
    {
        var keys = BuildCacheKeys(source, hostname, sourceIp, message, tags).ToArray();

        foreach (var cacheKey in keys)
        {
            var cached = await distributedCache.GetStringAsync(cacheKey, cancellationToken);
            if (string.IsNullOrWhiteSpace(cached))
            {
                continue;
            }

            var cachedResult = JsonSerializer.Deserialize<LogCorrelationDto>(cached, JsonOptions);
            if (cachedResult is not null)
            {
                return cachedResult with { Strategy = $"{cachedResult.Strategy}+cache" };
            }
        }

        var result = await ResolveFromIpamAsync(source, message, hostname, sourceIp, tags, cancellationToken);

        foreach (var cacheKey in keys)
        {
            await distributedCache.SetStringAsync(
                cacheKey,
                JsonSerializer.Serialize(result, JsonOptions),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
                },
                cancellationToken);
        }

        return result;
    }

    private async Task<LogCorrelationDto> ResolveFromIpamAsync(
        string source,
        string message,
        string? hostname,
        string? sourceIp,
        IReadOnlyDictionary<string, string> tags,
        CancellationToken cancellationToken)
    {
        var hostCandidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(source) && !IpRegex.IsMatch(source))
        {
            hostCandidates.Add(source.Trim());
        }

        if (!string.IsNullOrWhiteSpace(hostname))
        {
            hostCandidates.Add(hostname.Trim());
        }

        if (tags.TryGetValue("hostname", out var taggedHost) && !string.IsNullOrWhiteSpace(taggedHost))
        {
            hostCandidates.Add(taggedHost.Trim());
        }

        var ipCandidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(sourceIp))
        {
            ipCandidates.Add(sourceIp.Trim());
        }

        if (tags.TryGetValue("source_ip", out var taggedIp) && !string.IsNullOrWhiteSpace(taggedIp))
        {
            ipCandidates.Add(taggedIp.Trim());
        }

        foreach (Match match in IpRegex.Matches(message))
        {
            ipCandidates.Add(match.Value);
        }

        await using var connection = await ipamDataSource.OpenConnectionAsync(cancellationToken);

        if (hostCandidates.Count > 0)
        {
            var byName = await connection.QueryFirstOrDefaultAsync<ResolvedDeviceRow>(new CommandDefinition(
                """
                SELECT
                    device.id::text AS "DeviceId",
                    device.name AS "DeviceName",
                    region.name AS "RegionName",
                    datacenter.name AS "DatacenterName",
                    COALESCE(rack.name, '') AS "RackName",
                    NULL::text AS "IpAddress",
                    NULL::text AS "Prefix"
                FROM ipam.devices device
                INNER JOIN ipam.regions region ON region.id = device.region_id
                INNER JOIN ipam.datacenters datacenter ON datacenter.id = device.datacenter_id
                LEFT JOIN ipam.racks rack ON rack.id = device.rack_id
                WHERE lower(device.name) = ANY(@HostNames)
                LIMIT 1;
                """,
                new
                {
                    HostNames = hostCandidates.Select(item => item.ToLowerInvariant()).ToArray()
                },
                cancellationToken: cancellationToken));

            if (byName is not null)
            {
                return new LogCorrelationDto(
                    byName.DeviceId,
                    byName.DeviceName,
                    byName.RegionName,
                    byName.DatacenterName,
                    string.IsNullOrWhiteSpace(byName.RackName) ? null : byName.RackName,
                    byName.IpAddress,
                    byName.Prefix,
                    1.0,
                    "device-name");
            }
        }

        if (ipCandidates.Count > 0 || hostCandidates.Count > 0)
        {
            var byIpOrDns = await connection.QueryFirstOrDefaultAsync<ResolvedDeviceRow>(new CommandDefinition(
                """
                SELECT
                    device.id::text AS "DeviceId",
                    device.name AS "DeviceName",
                    region.name AS "RegionName",
                    datacenter.name AS "DatacenterName",
                    COALESCE(rack.name, '') AS "RackName",
                    ip.address AS "IpAddress",
                    prefix.cidr AS "Prefix"
                FROM ipam.ip_addresses ip
                INNER JOIN ipam.prefixes prefix ON prefix.id = ip.prefix_id
                INNER JOIN ipam.datacenters datacenter ON datacenter.id = prefix.datacenter_id
                INNER JOIN ipam.regions region ON region.id = prefix.region_id
                LEFT JOIN ipam.devices device ON lower(device.name) = lower(ip.dns_name)
                LEFT JOIN ipam.racks rack ON rack.id = device.rack_id
                WHERE
                    (cardinality(@IpCandidates) > 0 AND ip.address = ANY(@IpCandidates))
                    OR
                    (cardinality(@HostNames) > 0 AND lower(ip.dns_name) = ANY(@HostNames))
                LIMIT 1;
                """,
                new
                {
                    IpCandidates = ipCandidates.ToArray(),
                    HostNames = hostCandidates.Select(item => item.ToLowerInvariant()).ToArray()
                },
                cancellationToken: cancellationToken));

            if (byIpOrDns is not null && !string.IsNullOrWhiteSpace(byIpOrDns.DeviceId))
            {
                return new LogCorrelationDto(
                    byIpOrDns.DeviceId,
                    byIpOrDns.DeviceName,
                    byIpOrDns.RegionName,
                    byIpOrDns.DatacenterName,
                    string.IsNullOrWhiteSpace(byIpOrDns.RackName) ? null : byIpOrDns.RackName,
                    byIpOrDns.IpAddress,
                    byIpOrDns.Prefix,
                    0.92,
                    "ip-or-dns");
            }

            if (byIpOrDns is not null)
            {
                return new LogCorrelationDto(
                    null,
                    null,
                    byIpOrDns.RegionName,
                    byIpOrDns.DatacenterName,
                    null,
                    byIpOrDns.IpAddress,
                    byIpOrDns.Prefix,
                    0.55,
                    "ip-only");
            }
        }

        return new LogCorrelationDto(
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            0.0,
            "unmatched");
    }

    private static IEnumerable<string> BuildCacheKeys(
        string source,
        string? hostname,
        string? sourceIp,
        string message,
        IReadOnlyDictionary<string, string> tags)
    {
        if (!string.IsNullOrWhiteSpace(source))
        {
            yield return $"logs:corr:source:{source.Trim().ToLowerInvariant()}";
        }

        if (!string.IsNullOrWhiteSpace(hostname))
        {
            yield return $"logs:corr:host:{hostname.Trim().ToLowerInvariant()}";
        }

        if (!string.IsNullOrWhiteSpace(sourceIp))
        {
            yield return $"logs:corr:ip:{sourceIp.Trim()}";
        }

        if (tags.TryGetValue("source_ip", out var taggedIp) && !string.IsNullOrWhiteSpace(taggedIp))
        {
            yield return $"logs:corr:ip:{taggedIp.Trim()}";
        }

        if (tags.TryGetValue("hostname", out var taggedHost) && !string.IsNullOrWhiteSpace(taggedHost))
        {
            yield return $"logs:corr:host:{taggedHost.Trim().ToLowerInvariant()}";
        }

        foreach (Match match in IpRegex.Matches(message))
        {
            yield return $"logs:corr:ip:{match.Value}";
        }
    }

    private sealed record ResolvedDeviceRow(
        string? DeviceId,
        string? DeviceName,
        string? RegionName,
        string? DatacenterName,
        string? RackName,
        string? IpAddress,
        string? Prefix);
}
