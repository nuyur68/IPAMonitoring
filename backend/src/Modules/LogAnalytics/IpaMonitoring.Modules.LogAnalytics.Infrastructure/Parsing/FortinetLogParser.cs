using System.Text.RegularExpressions;
using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal sealed class FortinetLogParser : ILogVendorParser
{
    private static readonly Regex KvRegex = new(
        @"(?<key>[a-zA-Z0-9_]+)=(?:""(?<dq>[^""]*)""|(?<val>[^\s]+))",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly string[] Hints =
    [
        "DEVNAME=",
        "DEVID=",
        "FORTIGATE",
        "FORTIOS",
        "TYPE=",
        "SUBTYPE="
    ];

    public bool TryParse(string source, string rawLine, DateTimeOffset fallbackTimestamp, out ParsedLogEntry entry)
    {
        entry = default!;

        var line = rawLine.Trim();
        var upper = line.ToUpperInvariant();
        if (!Hints.Any(upper.Contains))
        {
            return false;
        }

        var kv = ParseKeyValues(line);
        var timestamp = LogParsingUtilities.ExtractTimestamp(line, fallbackTimestamp);
        var hostname = GetValue(kv, "devname") ?? LogParsingUtilities.ExtractHostname(source, line);
        var sourceIp = GetValue(kv, "srcip") ?? LogParsingUtilities.ExtractFirstIp(line);
        var eventCode = BuildEventCode(kv);
        var parser = ResolveParser(kv);
        var severity = ResolveSeverity(kv, line);
        var message = GetValue(kv, "msg") ?? line;

        var tags = LogParsingUtilities.BuildBaseTags(
            source,
            "Fortinet",
            parser,
            eventCode,
            severity,
            hostname,
            sourceIp);

        LogParsingUtilities.AddTagIfValue(tags, "dst_ip", GetValue(kv, "dstip"));
        LogParsingUtilities.AddTagIfValue(tags, "src_port", GetValue(kv, "srcport"));
        LogParsingUtilities.AddTagIfValue(tags, "dst_port", GetValue(kv, "dstport"));
        LogParsingUtilities.AddTagIfValue(tags, "protocol", GetValue(kv, "proto"));
        LogParsingUtilities.AddTagIfValue(tags, "action", GetValue(kv, "action"));
        LogParsingUtilities.AddTagIfValue(tags, "policy_id", GetValue(kv, "policyid"));
        LogParsingUtilities.AddTagIfValue(tags, "user", GetValue(kv, "user"));
        LogParsingUtilities.AddTagIfValue(tags, "session_id", GetValue(kv, "sessionid"));

        foreach (var (key, value) in kv)
        {
            if (tags.ContainsKey(key))
            {
                continue;
            }

            tags[key] = value;
        }

        entry = new ParsedLogEntry(
            timestamp,
            severity,
            "Fortinet",
            parser,
            eventCode,
            message,
            hostname,
            sourceIp,
            tags);
        return true;
    }

    private static Dictionary<string, string> ParseKeyValues(string line)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match match in KvRegex.Matches(line))
        {
            var key = match.Groups["key"].Value.Trim();
            var value = match.Groups["dq"].Success ? match.Groups["dq"].Value : match.Groups["val"].Value;

            if (key.Length == 0 || value.Length == 0)
            {
                continue;
            }

            result[key] = value.Trim();
        }

        return result;
    }

    private static string BuildEventCode(Dictionary<string, string> kv)
    {
        var type = GetValue(kv, "type");
        var subtype = GetValue(kv, "subtype");
        var action = GetValue(kv, "action");

        if (!string.IsNullOrWhiteSpace(type) && !string.IsNullOrWhiteSpace(subtype))
        {
            return LogParsingUtilities.NormalizeEventCode($"{type}:{subtype}:{action ?? "n/a"}");
        }

        var logId = GetValue(kv, "logid");
        if (!string.IsNullOrWhiteSpace(logId))
        {
            return LogParsingUtilities.NormalizeEventCode($"LOGID:{logId}");
        }

        return "N/A";
    }

    private static string ResolveParser(Dictionary<string, string> kv)
    {
        var type = GetValue(kv, "type")?.ToLowerInvariant();
        var subtype = GetValue(kv, "subtype")?.ToLowerInvariant();

        return (type, subtype) switch
        {
            ("traffic", _) => "fortinet-traffic",
            ("utm", _) => "fortinet-utm",
            ("event", "system") => "fortinet-system",
            ("event", "vpn") => "fortinet-vpn",
            ("vpn", _) => "fortinet-vpn",
            ("anomaly", _) => "fortinet-security",
            _ => "fortinet-kv"
        };
    }

    private static LogSeverity ResolveSeverity(Dictionary<string, string> kv, string line)
    {
        var level = GetValue(kv, "level")?.ToLowerInvariant();
        if (level is not null)
        {
            return level switch
            {
                "alert" or "critical" => LogSeverity.Critical,
                "error" => LogSeverity.Error,
                "warning" => LogSeverity.Warning,
                "notice" or "information" or "info" => LogSeverity.Information,
                "debug" => LogSeverity.Debug,
                _ => LogParsingUtilities.ResolveSeverityByKeywords(line)
            };
        }

        return LogParsingUtilities.ResolveSeverityByKeywords(line);
    }

    private static string? GetValue(Dictionary<string, string> kv, string key)
    {
        return kv.TryGetValue(key, out var value) ? value : null;
    }
}
