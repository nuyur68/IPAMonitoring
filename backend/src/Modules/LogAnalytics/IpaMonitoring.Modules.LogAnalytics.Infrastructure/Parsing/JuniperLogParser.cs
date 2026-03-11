using System.Text.RegularExpressions;
using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal sealed class JuniperLogParser : ILogVendorParser
{
    private static readonly Regex RtFlowRegex = new(
        @"\b(?<code>RT_FLOW_[A-Z_]+)\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex GenericCodeRegex = new(
        @"\b(?<code>(?:RPD|CHASSISD|UI|KMD|DFWD|RT_IDS)_[A-Z_]+)\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex SrcIpRegex = new(
        @"\bsrc(?:=|\s+)(?<ip>(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d))\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex DstIpRegex = new(
        @"\bdst(?:=|\s+)(?<ip>(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d))\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly string[] Hints = ["RT_FLOW", "JUNOS", "JUNIPER"];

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
        var eventCode = ResolveEventCode(line);
        var severity = ResolveSeverity(eventCode, line);
        var hostname = LogParsingUtilities.ExtractHostname(source, line);
        var sourceIp = ResolveSourceIp(line);
        var parser = ResolveParser(eventCode);

        var tags = LogParsingUtilities.BuildBaseTags(
            source,
            "Juniper",
            parser,
            eventCode,
            severity,
            hostname,
            sourceIp);

        var dstIp = ResolveDestinationIp(line);
        LogParsingUtilities.AddTagIfValue(tags, "dst_ip", dstIp);

        entry = new ParsedLogEntry(
            timestamp,
            severity,
            "Juniper",
            parser,
            eventCode,
            line,
            hostname,
            sourceIp,
            tags);
        return true;
    }

    private static string ResolveEventCode(string line)
    {
        var match = RtFlowRegex.Match(line);
        if (match.Success)
        {
            return match.Groups["code"].Value;
        }

        var genericMatch = GenericCodeRegex.Match(line);
        return genericMatch.Success ? genericMatch.Groups["code"].Value : "N/A";
    }

    private static string ResolveParser(string eventCode)
    {
        if (eventCode.StartsWith("RT_FLOW", StringComparison.OrdinalIgnoreCase)
            || eventCode.StartsWith("RT_IDS", StringComparison.OrdinalIgnoreCase))
        {
            return "juniper-security";
        }

        if (eventCode.StartsWith("RPD_", StringComparison.OrdinalIgnoreCase))
        {
            return "juniper-routing";
        }

        if (eventCode.StartsWith("CHASSISD_", StringComparison.OrdinalIgnoreCase))
        {
            return "juniper-platform";
        }

        if (eventCode.StartsWith("UI_", StringComparison.OrdinalIgnoreCase))
        {
            return "juniper-auth";
        }

        return "juniper-junos";
    }

    private static LogSeverity ResolveSeverity(string eventCode, string line)
    {
        if (eventCode.Contains("DENY", StringComparison.OrdinalIgnoreCase))
        {
            return LogSeverity.Warning;
        }

        if (eventCode.Contains("CREATE", StringComparison.OrdinalIgnoreCase))
        {
            return LogSeverity.Information;
        }

        if (eventCode.Contains("CLOSE", StringComparison.OrdinalIgnoreCase))
        {
            return LogSeverity.Debug;
        }

        return LogParsingUtilities.ResolveSeverityByKeywords(line);
    }

    private static string? ResolveSourceIp(string line)
    {
        var match = SrcIpRegex.Match(line);
        return match.Success ? match.Groups["ip"].Value : LogParsingUtilities.ExtractFirstIp(line);
    }

    private static string? ResolveDestinationIp(string line)
    {
        var match = DstIpRegex.Match(line);
        return match.Success ? match.Groups["ip"].Value : null;
    }
}
