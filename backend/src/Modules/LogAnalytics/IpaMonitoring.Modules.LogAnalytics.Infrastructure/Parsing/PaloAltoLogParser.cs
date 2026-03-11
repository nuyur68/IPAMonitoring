using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal sealed class PaloAltoLogParser : ILogVendorParser
{
    private static readonly string[] TypeTokens =
    [
        "TRAFFIC",
        "THREAT",
        "SYSTEM",
        "CONFIG",
        "GLOBALPROTECT",
        "HIPMATCH"
    ];

    private static readonly string[] ActionTokens =
    [
        "allow",
        "deny",
        "drop",
        "reset-client",
        "reset-server",
        "block-ip",
        "alert"
    ];

    private static readonly string[] Hints =
    [
        ",TRAFFIC,",
        ",THREAT,",
        ",SYSTEM,",
        ",CONFIG,",
        "GLOBALPROTECT",
        "PALO ALTO",
        "PAN-OS"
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

        var timestamp = LogParsingUtilities.ExtractTimestamp(line, fallbackTimestamp);
        var csv = line.Split(',', StringSplitOptions.None);
        var typeIndex = Array.FindIndex(csv, token => IsTypeToken(token));
        var type = typeIndex >= 0 ? NormalizeNullable(csv[typeIndex]) : null;
        var subtype = typeIndex >= 0 && typeIndex + 1 < csv.Length ? NormalizeNullable(csv[typeIndex + 1]) : null;
        var action = csv.Select(NormalizeNullable).FirstOrDefault(token => !string.IsNullOrWhiteSpace(token) && ActionTokens.Contains(token, StringComparer.OrdinalIgnoreCase));
        var eventCode = ResolveEventCode(type, subtype, action);
        var parser = ResolveParser(type);
        var severity = ResolveSeverity(type, line);
        var sourceIp = ResolveSourceIp(csv, line);
        var destinationIp = ResolveDestinationIp(csv, line);
        var hostname = !string.IsNullOrWhiteSpace(source) && !LogParsingUtilities.IpRegex.IsMatch(source)
            ? source.Trim()
            : null;

        var tags = LogParsingUtilities.BuildBaseTags(
            source,
            "Palo Alto",
            parser,
            eventCode,
            severity,
            hostname,
            sourceIp);

        LogParsingUtilities.AddTagIfValue(tags, "type", type);
        LogParsingUtilities.AddTagIfValue(tags, "subtype", subtype);
        LogParsingUtilities.AddTagIfValue(tags, "dst_ip", destinationIp);
        LogParsingUtilities.AddTagIfValue(tags, "action", action);
        LogParsingUtilities.AddTagIfValue(tags, "app", FindApp(csv));
        LogParsingUtilities.AddTagIfValue(tags, "rule", FindRule(csv));

        entry = new ParsedLogEntry(
            timestamp,
            severity,
            "Palo Alto",
            parser,
            eventCode,
            line,
            hostname,
            sourceIp,
            tags);
        return true;
    }

    private static string ResolveEventCode(string? type, string? subtype, string? action)
    {
        if (!string.IsNullOrWhiteSpace(type))
        {
            return LogParsingUtilities.NormalizeEventCode($"{type}:{subtype ?? "n/a"}:{action ?? "n/a"}");
        }

        return "N/A";
    }

    private static string ResolveParser(string? type)
    {
        return type?.ToUpperInvariant() switch
        {
            "TRAFFIC" => "paloalto-traffic",
            "THREAT" => "paloalto-threat",
            "SYSTEM" => "paloalto-system",
            "CONFIG" => "paloalto-config",
            "GLOBALPROTECT" => "paloalto-vpn",
            _ => "paloalto-csv"
        };
    }

    private static LogSeverity ResolveSeverity(string? type, string line)
    {
        return type?.ToUpperInvariant() switch
        {
            "THREAT" => LogSeverity.Warning,
            "SYSTEM" or "CONFIG" => LogParsingUtilities.ResolveSeverityByKeywords(line, LogSeverity.Information),
            _ => LogParsingUtilities.ResolveSeverityByKeywords(line, LogSeverity.Information)
        };
    }

    private static string? ResolveSourceIp(IReadOnlyList<string> csv, string line)
    {
        var ips = LogParsingUtilities.IpRegex.Matches(line).Select(match => match.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (ips.Length > 0)
        {
            return ips[0];
        }

        return csv.Count > 7 ? NormalizeNullable(csv[7]) : null;
    }

    private static string? ResolveDestinationIp(IReadOnlyList<string> csv, string line)
    {
        var ips = LogParsingUtilities.IpRegex.Matches(line).Select(match => match.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (ips.Length > 1)
        {
            return ips[1];
        }

        return csv.Count > 8 ? NormalizeNullable(csv[8]) : null;
    }

    private static string? FindApp(IReadOnlyList<string> csv)
    {
        return csv.Select(NormalizeNullable)
            .FirstOrDefault(item => item is not null
                && item.Length > 1
                && item.All(symbol => char.IsLetterOrDigit(symbol) || symbol is '-' or '_')
                && item is not "allow" and not "deny" and not "drop");
    }

    private static string? FindRule(IReadOnlyList<string> csv)
    {
        return csv.Select(NormalizeNullable)
            .FirstOrDefault(item => item is not null
                && (item.Contains("rule", StringComparison.OrdinalIgnoreCase)
                    || item.Contains("policy", StringComparison.OrdinalIgnoreCase)));
    }

    private static bool IsTypeToken(string value)
    {
        var normalized = NormalizeNullable(value);
        return !string.IsNullOrWhiteSpace(normalized)
            && TypeTokens.Contains(normalized, StringComparer.OrdinalIgnoreCase);
    }

    private static string? NormalizeNullable(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var result = value.Trim();
        return result == "0.0.0.0" ? null : result;
    }
}
