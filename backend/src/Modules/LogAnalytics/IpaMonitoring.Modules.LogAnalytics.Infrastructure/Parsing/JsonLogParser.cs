using System.Text.Json;
using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal sealed class JsonLogParser : ILogVendorParser
{
    public bool TryParse(string source, string rawLine, DateTimeOffset fallbackTimestamp, out ParsedLogEntry entry)
    {
        entry = default!;

        var line = rawLine.Trim();
        if (!line.StartsWith('{') || !line.EndsWith('}'))
        {
            return false;
        }

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(line);
        }
        catch
        {
            return false;
        }

        using (document)
        {
            var root = document.RootElement;
            var vendor = GetString(root, "vendor", "device_vendor", "manufacturer") ?? "Generic-JSON";
            var parser = GetString(root, "parser", "source_type", "event_type") ?? "json-log";
            var eventCode = LogParsingUtilities.NormalizeEventCode(
                GetString(root, "event_code", "eventCode", "code", "signature") ?? "N/A");

            var message = GetString(root, "message", "msg", "description", "text") ?? line;
            var hostname = GetString(root, "hostname", "host", "device", "computer")
                ?? LogParsingUtilities.ExtractHostname(source, line);
            var sourceIp = GetString(root, "source_ip", "src_ip", "ip", "device_ip")
                ?? LogParsingUtilities.ExtractFirstIp(message)
                ?? LogParsingUtilities.ExtractFirstIp(line);

            var severity = ResolveSeverity(root, message);
            var timestamp = ResolveTimestamp(root, fallbackTimestamp);

            var tags = LogParsingUtilities.BuildBaseTags(
                source,
                vendor,
                parser,
                eventCode,
                severity,
                hostname,
                sourceIp);

            foreach (var property in root.EnumerateObject())
            {
                if (tags.ContainsKey(property.Name))
                {
                    continue;
                }

                var value = property.Value.ValueKind switch
                {
                    JsonValueKind.String => property.Value.GetString(),
                    JsonValueKind.Number => property.Value.GetRawText(),
                    JsonValueKind.True => "true",
                    JsonValueKind.False => "false",
                    _ => null
                };

                if (string.IsNullOrWhiteSpace(value))
                {
                    continue;
                }

                tags[property.Name] = value.Trim();
            }

            entry = new ParsedLogEntry(
                timestamp,
                severity,
                vendor,
                parser,
                eventCode,
                message,
                hostname,
                sourceIp,
                tags);

            return true;
        }
    }

    private static DateTimeOffset ResolveTimestamp(JsonElement root, DateTimeOffset fallbackTimestamp)
    {
        var candidates = new[]
        {
            GetString(root, "timestamp"),
            GetString(root, "@timestamp"),
            GetString(root, "time"),
            GetString(root, "ts")
        };

        foreach (var candidate in candidates)
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            if (DateTimeOffset.TryParse(candidate, out var parsed))
            {
                return parsed;
            }
        }

        if (root.TryGetProperty("timestamp_unix", out var unixProp) && unixProp.TryGetInt64(out var unix))
        {
            return DateTimeOffset.FromUnixTimeSeconds(unix);
        }

        return fallbackTimestamp;
    }

    private static LogSeverity ResolveSeverity(JsonElement root, string message)
    {
        var rawSeverity = GetString(root, "severity", "level", "log_level");
        if (!string.IsNullOrWhiteSpace(rawSeverity))
        {
            return rawSeverity.Trim().ToLowerInvariant() switch
            {
                "critical" or "fatal" => LogSeverity.Critical,
                "error" => LogSeverity.Error,
                "warning" or "warn" => LogSeverity.Warning,
                "information" or "info" or "notice" => LogSeverity.Information,
                "debug" or "trace" => LogSeverity.Debug,
                _ => LogParsingUtilities.ResolveSeverityByKeywords($"{rawSeverity} {message}", LogSeverity.Information)
            };
        }

        return LogParsingUtilities.ResolveSeverityByKeywords(message, LogSeverity.Information);
    }

    private static string? GetString(JsonElement root, params string[] names)
    {
        foreach (var name in names)
        {
            if (!root.TryGetProperty(name, out var prop))
            {
                continue;
            }

            var value = prop.ValueKind switch
            {
                JsonValueKind.String => prop.GetString(),
                JsonValueKind.Number => prop.GetRawText(),
                JsonValueKind.True => "true",
                JsonValueKind.False => "false",
                _ => null
            };

            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }
}
