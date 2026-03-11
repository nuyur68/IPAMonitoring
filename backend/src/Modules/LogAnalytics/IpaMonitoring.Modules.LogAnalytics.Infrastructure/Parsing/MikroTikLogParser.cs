using System.Text.RegularExpressions;
using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal sealed class MikroTikLogParser : ILogVendorParser
{
    private static readonly Regex TopicRegex = new(
        @"\b(?<topics>(?:[a-zA-Z\-]+,){1,6}[a-zA-Z\-]+)\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex InterfaceRegex = new(
        @"\b(?:interface|on)\s+(?<iface>[a-zA-Z0-9_.\-\/]+)\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly string[] Hints =
    [
        "MIKROTIK",
        "ROUTEROS",
        "FIREWALL,",
        "WIRELESS,",
        "SYSTEM,",
        "IPSEC,",
        "ROUTING,"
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
        var topic = ResolveTopic(line);
        var parser = ResolveParser(topic);
        var severity = ResolveSeverity(topic, line);
        var hostname = LogParsingUtilities.ExtractHostname(source, line);
        var sourceIp = LogParsingUtilities.ExtractFirstIp(line);

        var tags = LogParsingUtilities.BuildBaseTags(
            source,
            "MikroTik",
            parser,
            topic,
            severity,
            hostname,
            sourceIp);

        LogParsingUtilities.AddTagIfValue(tags, "topic", topic);
        EnrichInterface(tags, line);

        entry = new ParsedLogEntry(
            timestamp,
            severity,
            "MikroTik",
            parser,
            topic,
            line,
            hostname,
            sourceIp,
            tags);
        return true;
    }

    private static string ResolveTopic(string line)
    {
        var match = TopicRegex.Match(line);
        if (match.Success)
        {
            return LogParsingUtilities.NormalizeEventCode(match.Groups["topics"].Value.Replace(',', ':'));
        }

        return "N/A";
    }

    private static string ResolveParser(string topic)
    {
        if (topic.StartsWith("FIREWALL", StringComparison.OrdinalIgnoreCase))
        {
            return "mikrotik-firewall";
        }

        if (topic.StartsWith("IPSEC", StringComparison.OrdinalIgnoreCase))
        {
            return "mikrotik-ipsec";
        }

        if (topic.StartsWith("ROUTING", StringComparison.OrdinalIgnoreCase)
            || topic.StartsWith("BGP", StringComparison.OrdinalIgnoreCase)
            || topic.StartsWith("OSPF", StringComparison.OrdinalIgnoreCase))
        {
            return "mikrotik-routing";
        }

        return "mikrotik-topics";
    }

    private static LogSeverity ResolveSeverity(string topic, string line)
    {
        if (topic.Contains("ERROR", StringComparison.OrdinalIgnoreCase))
        {
            return LogSeverity.Error;
        }

        if (topic.Contains("WARNING", StringComparison.OrdinalIgnoreCase))
        {
            return LogSeverity.Warning;
        }

        if (topic.Contains("DEBUG", StringComparison.OrdinalIgnoreCase))
        {
            return LogSeverity.Debug;
        }

        return LogParsingUtilities.ResolveSeverityByKeywords(line);
    }

    private static void EnrichInterface(Dictionary<string, string> tags, string line)
    {
        var interfaceMatch = InterfaceRegex.Match(line);
        if (!interfaceMatch.Success)
        {
            return;
        }

        LogParsingUtilities.AddTagIfValue(tags, "interface", interfaceMatch.Groups["iface"].Value);
    }
}
