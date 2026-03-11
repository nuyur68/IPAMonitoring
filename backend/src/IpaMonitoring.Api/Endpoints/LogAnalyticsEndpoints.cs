using System.Security.Claims;
using IpaMonitoring.Modules.Ipam.Application.Dtos;
using IpaMonitoring.Modules.Ipam.Application.Interfaces;
using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;
using IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;
using IpaMonitoring.Modules.LogAnalytics.Contracts.Requests;
using IpaMonitoring.Modules.LogAnalytics.Contracts.Responses;
using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Api.Endpoints;

public static class LogAnalyticsEndpoints
{
    public static RouteGroupBuilder MapLogAnalyticsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/logs").WithTags("Logs");

        group.MapGet("/events", async (
            int? take,
            string? query,
            string? deviceId,
            ILogQueryService queryService,
            CancellationToken cancellationToken) =>
        {
            var requestedTake = Math.Clamp(take ?? 100, 1, 500);
            var events = await queryService.GetRecentAsync(requestedTake, query, deviceId, cancellationToken);

            var response = events
                .Select(logEvent => new LogEventResponse(
                    logEvent.Id,
                    logEvent.Timestamp,
                    logEvent.Source,
                    logEvent.Severity.ToString(),
                    logEvent.Vendor,
                    logEvent.Parser,
                    logEvent.EventCode,
                    logEvent.Hostname,
                    logEvent.DeviceIp,
                    logEvent.Message,
                    new LogCorrelationResponse(
                        logEvent.Correlation.DeviceId,
                        logEvent.Correlation.DeviceName,
                        logEvent.Correlation.RegionName,
                        logEvent.Correlation.DatacenterName,
                        logEvent.Correlation.RackName,
                        logEvent.Correlation.IpAddress,
                        logEvent.Correlation.Prefix,
                        logEvent.Correlation.Confidence,
                        logEvent.Correlation.Strategy),
                    new LogAiInsightResponse(
                        logEvent.AiInsight.Category,
                        logEvent.AiInsight.Summary,
                        logEvent.AiInsight.RecommendedAction,
                        logEvent.AiInsight.Confidence,
                        logEvent.AiInsight.Model),
                    logEvent.Tags))
                .ToArray();

            return Results.Ok(response);
        });

        group.MapGet("/devices", async (
            string? query,
            string? region,
            string? datacenter,
            string? rack,
            IIpamReadService ipamReadService,
            IMonitoringSettingsService monitoringSettingsService,
            ILogQueryService queryService,
            CancellationToken cancellationToken) =>
        {
            var snapshot = await ipamReadService.GetSnapshotAsync(cancellationToken);
            var settings = await monitoringSettingsService.GetAllAsync(cancellationToken);
            var recentEvents = await queryService.GetRecentAsync(5000, null, null, cancellationToken);

            var response = snapshot.Devices
                .Select(device =>
                {
                    settings.TryGetValue(device.Id, out var itemSettings);
                    return BuildDeviceSummary(device, snapshot, recentEvents, itemSettings);
                })
                .Where(item => MatchesDeviceFilters(item, query, region, datacenter, rack))
                .OrderBy(item => item.DeviceName, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return Results.Ok(response);
        });

        group.MapGet("/devices/{deviceId:guid}", async (
            Guid deviceId,
            IIpamReadService ipamReadService,
            IMonitoringSettingsService monitoringSettingsService,
            ILogQueryService queryService,
            CancellationToken cancellationToken) =>
        {
            var snapshot = await ipamReadService.GetSnapshotAsync(cancellationToken);
            var device = snapshot.Devices.FirstOrDefault(item => item.Id == deviceId);
            if (device is null)
            {
                return Results.NotFound($"Device '{deviceId}' was not found in IPAM.");
            }

            var deviceEvents = (await queryService.GetRecentAsync(2000, null, deviceId.ToString(), cancellationToken))
                .OrderByDescending(item => item.Timestamp)
                .ToArray();

            if (deviceEvents.Length == 0)
            {
                deviceEvents = (await queryService.GetRecentAsync(2000, device.Name, null, cancellationToken))
                    .Where(item => IsEventBelongsToDevice(item, device))
                    .OrderByDescending(item => item.Timestamp)
                    .ToArray();
            }

            var settings = await monitoringSettingsService.GetByDeviceAsync(deviceId, cancellationToken);
            var summary = BuildDeviceSummary(device, snapshot, deviceEvents, settings);
            var aiCategoryStats = deviceEvents
                .GroupBy(item => string.IsNullOrWhiteSpace(item.AiInsight.Category) ? "unknown" : item.AiInsight.Category)
                .Select(group => new MonitoringAiCategoryStatsResponse(group.Key, group.Count()))
                .OrderByDescending(item => item.Count)
                .ThenBy(item => item.Category, StringComparer.OrdinalIgnoreCase)
                .Take(8)
                .ToArray();

            return Results.Ok(new MonitoringDeviceDetailsResponse(
                summary.DeviceId,
                summary.DeviceName,
                device.Category,
                device.Description,
                summary.RegionName,
                summary.DatacenterName,
                summary.RackName,
                device.InterfaceCount,
                summary.SourceIp,
                summary.ManagementIp,
                summary.Status,
                summary.IsConnected,
                summary.MonitoringEnabled,
                summary.SnmpEnabled,
                summary.SnmpConnected,
                summary.HasProblems,
                settings.SnmpVersion,
                settings.SnmpHost,
                settings.SnmpPort,
                summary.LastLogAt,
                summary.LastSeverity,
                summary.LogTypes,
                aiCategoryStats));
        });

        group.MapGet("/monitoring/settings/{deviceId:guid}", async (
            Guid deviceId,
            IMonitoringSettingsService monitoringSettingsService,
            CancellationToken cancellationToken) =>
        {
            var settings = await monitoringSettingsService.GetByDeviceAsync(deviceId, cancellationToken);
            return Results.Ok(ToSettingsResponse(settings));
        });

        group.MapPut("/monitoring/settings/{deviceId:guid}", async (
            Guid deviceId,
            UpsertMonitoringDeviceSettingsRequest request,
            IMonitoringSettingsService monitoringSettingsService,
            CancellationToken cancellationToken) =>
        {
            MonitoringDeviceSettingDto updated;
            try
            {
                updated = await monitoringSettingsService.UpsertAsync(
                    deviceId,
                    new(
                        request.MonitoringEnabled,
                        request.SnmpEnabled,
                        request.SnmpVersion,
                        request.SnmpHost,
                        request.SnmpPort,
                        request.SnmpCommunity),
                    cancellationToken);
            }
            catch (InvalidOperationException exception)
            {
                return Results.BadRequest(exception.Message);
            }

            return Results.Ok(ToSettingsResponse(updated));
        });

        group.MapPost("/ingest", async (
            IngestLogsRequest request,
            ILogIngestionQueue queue,
            CancellationToken cancellationToken) =>
        {
            if (request.Lines is null || request.Lines.Count == 0)
            {
                return Results.BadRequest("Request must contain at least one log line.");
            }

            var batchId = await queue.EnqueueAsync(
                request.Source,
                request.Lines,
                new(
                    request.SourceIp,
                    request.Hostname,
                    request.VendorHint,
                    request.DeviceHint,
                    request.Metadata),
                cancellationToken);

            return Results.Accepted(
                "/api/v1/logs/events",
                new IngestLogsResponse(batchId, "Queued", request.Lines.Count));
        });

        group.MapPost("/feedback", async (
            SubmitLogFeedbackRequest request,
            HttpContext httpContext,
            ILogQueryService queryService,
            ILogLearningService learningService,
            CancellationToken cancellationToken) =>
        {
            var userLogin = httpContext.User.FindFirstValue(ClaimTypes.Name) ?? "operator";
            var userFullName = httpContext.User.FindFirstValue("full_name") ?? userLogin;

            var message = request.Message;
            var vendor = request.Vendor;
            var parser = request.Parser;

            if ((string.IsNullOrWhiteSpace(message) || string.IsNullOrWhiteSpace(vendor) || string.IsNullOrWhiteSpace(parser))
                && request.EventId is not null)
            {
                var logEvent = await queryService.GetByIdAsync(request.EventId.Value, cancellationToken);
                if (logEvent is not null)
                {
                    message = string.IsNullOrWhiteSpace(message) ? logEvent.Message : message;
                    vendor = string.IsNullOrWhiteSpace(vendor) ? logEvent.Vendor : vendor;
                    parser = string.IsNullOrWhiteSpace(parser) ? logEvent.Parser : parser;
                }
            }

            await learningService.SaveFeedbackAsync(
                new(
                    request.EventId,
                    message ?? string.Empty,
                    vendor ?? "Generic",
                    parser ?? "generic-line",
                    request.CorrectedCategory,
                    request.CorrectedSummary,
                    request.CorrectedDeviceId,
                    request.CorrectedDeviceName,
                    userLogin,
                    userFullName),
                cancellationToken);

            return Results.Ok(new SubmitLogFeedbackResponse(true, "Feedback saved."));
        });

        return group;
    }

    private static MonitoringDeviceSummaryResponse BuildDeviceSummary(
        NetworkDeviceDto device,
        IpamSnapshotDto snapshot,
        IReadOnlyCollection<LogEventDto> events,
        MonitoringDeviceSettingDto? settings)
    {
        var deviceEvents = events
            .Where(logEvent => IsEventBelongsToDevice(logEvent, device))
            .OrderByDescending(logEvent => logEvent.Timestamp)
            .ToArray();

        var latestEvent = deviceEvents.FirstOrDefault();
        var managementIp = ResolveManagementIp(snapshot, device);
        var sourceIp = latestEvent?.DeviceIp
            ?? latestEvent?.Correlation.IpAddress
            ?? managementIp;

        var monitoringEnabled = settings?.MonitoringEnabled ?? true;
        var snmpEnabled = monitoringEnabled && (settings?.SnmpEnabled ?? false);
        var isConnected = latestEvent is not null && latestEvent.Timestamp >= DateTimeOffset.UtcNow.AddMinutes(-20);
        var snmpConnected = snmpEnabled
            && latestEvent is not null
            && latestEvent.Timestamp >= DateTimeOffset.UtcNow.AddMinutes(-60)
            && deviceEvents.Any(IsSnmpEvent);
        var status = ResolveStatus(latestEvent, isConnected);
        var hasProblems = monitoringEnabled
            && (!isConnected
                || status is "Критично" or "Ошибка"
                || (snmpEnabled && !snmpConnected));

        var logTypes = deviceEvents
            .Select(ResolveLogType)
            .Where(type => !string.IsNullOrWhiteSpace(type))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(6)
            .ToArray();

        if (logTypes.Length == 0)
        {
            logTypes = ["Не поступают"];
        }

        return new MonitoringDeviceSummaryResponse(
            device.Id,
            device.Name,
            device.RegionName,
            device.DatacenterName,
            device.RackName,
            sourceIp,
            managementIp,
            status,
            isConnected,
            monitoringEnabled,
            snmpEnabled,
            snmpConnected,
            hasProblems,
            latestEvent?.Timestamp,
            latestEvent?.Severity.ToString(),
            logTypes);
    }

    private static bool IsEventBelongsToDevice(LogEventDto logEvent, NetworkDeviceDto device)
    {
        if (string.Equals(logEvent.Correlation.DeviceId, device.Id.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(logEvent.Correlation.DeviceName)
            && string.Equals(logEvent.Correlation.DeviceName, device.Name, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!string.IsNullOrWhiteSpace(logEvent.Hostname)
            && string.Equals(logEvent.Hostname, device.Name, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    private static string? ResolveManagementIp(IpamSnapshotDto snapshot, NetworkDeviceDto device)
    {
        var byDns = snapshot.IpAddresses
            .FirstOrDefault(ipAddress => string.Equals(ipAddress.DnsName, device.Name, StringComparison.OrdinalIgnoreCase));
        if (byDns is not null)
        {
            return byDns.Address;
        }

        var byService = snapshot.IpAddresses
            .FirstOrDefault(ipAddress =>
                ipAddress.Service.Contains("mgmt", StringComparison.OrdinalIgnoreCase)
                && ipAddress.Description.Contains(device.Name, StringComparison.OrdinalIgnoreCase));
        return byService?.Address;
    }

    private static string ResolveStatus(LogEventDto? latestEvent, bool isConnected)
    {
        if (latestEvent is null)
        {
            return "Нет логов";
        }

        if (!isConnected)
        {
            return "Неактивно";
        }

        return latestEvent.Severity switch
        {
            LogSeverity.Critical => "Критично",
            LogSeverity.Error => "Ошибка",
            LogSeverity.Warning => "Внимание",
            _ => "Норма"
        };
    }

    private static string ResolveLogType(LogEventDto logEvent)
    {
        var vendor = string.IsNullOrWhiteSpace(logEvent.Vendor) ? "Generic" : logEvent.Vendor.Trim();
        var parser = string.IsNullOrWhiteSpace(logEvent.Parser) ? "generic" : logEvent.Parser.Trim();
        return $"{vendor}/{parser}";
    }

    private static bool IsSnmpEvent(LogEventDto logEvent)
    {
        if (logEvent.Parser.Contains("snmp", StringComparison.OrdinalIgnoreCase)
            || logEvent.EventCode.Contains("SNMP", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return logEvent.Tags.Keys.Any(key => key.Contains("snmp", StringComparison.OrdinalIgnoreCase));
    }

    private static bool MatchesDeviceFilters(
        MonitoringDeviceSummaryResponse item,
        string? query,
        string? region,
        string? datacenter,
        string? rack)
    {
        if (!string.IsNullOrWhiteSpace(region)
            && !string.Equals(item.RegionName, region.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(datacenter)
            && !string.Equals(item.DatacenterName, datacenter.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(rack)
            && !string.Equals(item.RackName, rack.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(query))
        {
            return true;
        }

        var normalizedQuery = query.Trim().ToLowerInvariant();
        var payload = string.Join(
            ' ',
            item.DeviceName,
            item.SourceIp ?? string.Empty,
            item.ManagementIp ?? string.Empty,
            item.RegionName,
            item.DatacenterName,
            item.RackName ?? string.Empty,
            item.Status,
            item.MonitoringEnabled ? "monitoring-enabled" : "monitoring-disabled",
            item.SnmpEnabled ? "snmp-enabled" : "snmp-disabled",
            item.LastSeverity ?? string.Empty,
            string.Join(' ', item.LogTypes)).ToLowerInvariant();

        return payload.Contains(normalizedQuery, StringComparison.Ordinal);
    }

    private static MonitoringDeviceSettingsResponse ToSettingsResponse(MonitoringDeviceSettingDto settings)
    {
        return new MonitoringDeviceSettingsResponse(
            settings.DeviceId,
            settings.MonitoringEnabled,
            settings.SnmpEnabled,
            settings.SnmpVersion,
            settings.SnmpHost,
            settings.SnmpPort,
            settings.SnmpCommunity,
            settings.UpdatedAt);
    }
}
