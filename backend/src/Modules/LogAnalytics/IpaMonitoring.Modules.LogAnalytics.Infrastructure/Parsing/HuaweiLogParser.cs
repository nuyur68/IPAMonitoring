using System.Text.RegularExpressions;
using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal sealed class HuaweiLogParser : ILogVendorParser
{
    private static readonly Regex HuaweiVrpRegex = new(
        @"%%(?<board>\d{2})?(?<module>[A-Z0-9_]+)\/(?<sev>[0-7])\/(?<event>[A-Z0-9_]+)\([a-z]\)(?:\[(?<idx>[^\]]*)\])?:\s*(?<msg>.+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex HuaweiSimpleRegex = new(
        @"%%(?<module>[A-Z0-9_]+)\/(?<sev>[0-7])\/(?<event>[A-Z0-9_]+):\s*(?<msg>.+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex InterfaceRegex = new(
        @"\b(?<iface>(?:GigabitEthernet|GE|XGigabitEthernet|10GE|Eth-Trunk|Vlanif|LoopBack|NULL)\S+)\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex PeerRegex = new(
        @"\bpeer\s+(?<peer>(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d))\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex KeyValueRegex = new(
        @"\b(?<key>ifName|interface|peer|src|dst|vpn-instance|vrf)\s*[=:]\s*(?<value>[^\s,;]+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly string[] VendorHints =
    [
        "%%01",
        "%%02",
        "HUAWEI",
        "VRP",
        "IFPDT/",
        "BGP/",
        "OSPF/",
        "USG",
        "FIREWALL"
    ];

    public bool TryParse(string source, string rawLine, DateTimeOffset fallbackTimestamp, out ParsedLogEntry entry)
    {
        entry = default!;

        var line = rawLine.Trim();
        var upper = line.ToUpperInvariant();
        if (!VendorHints.Any(upper.Contains))
        {
            return false;
        }

        var timestamp = LogParsingUtilities.ExtractTimestamp(line, fallbackTimestamp);
        var hostname = LogParsingUtilities.ExtractHostname(source, line);
        var sourceIp = LogParsingUtilities.ExtractFirstIp(line);

        var vrpMatch = HuaweiVrpRegex.Match(line);
        if (!vrpMatch.Success)
        {
            vrpMatch = HuaweiSimpleRegex.Match(line);
        }

        if (!vrpMatch.Success)
        {
            return false;
        }

        var module = vrpMatch.Groups["module"].Value.Trim().ToUpperInvariant();
        var eventName = vrpMatch.Groups["event"].Value.Trim().ToUpperInvariant();
        var severity = ParseSeverity(vrpMatch.Groups["sev"].Value, line);
        var message = vrpMatch.Groups["msg"].Value.Trim();
        var eventCode = LogParsingUtilities.NormalizeEventCode($"{module}:{eventName}");

        var parser = module switch
        {
            "BGP" => "huawei-bgp",
            "OSPF" => "huawei-ospf",
            "IFPDT" or "IFNET" => "huawei-interface",
            "MPLS" => "huawei-mpls",
            "L3VPN" => "huawei-vpn",
            "L2IF" => "huawei-interface",
            "SEC" or "FIREWALL" => "huawei-security",
            _ => "huawei-vrp"
        };

        var tags = LogParsingUtilities.BuildBaseTags(
            source,
            "Huawei",
            parser,
            eventCode,
            severity,
            hostname,
            sourceIp);

        LogParsingUtilities.AddTagIfValue(tags, "module", module);
        LogParsingUtilities.AddTagIfValue(tags, "event_name", eventName);
        LogParsingUtilities.AddTagIfValue(tags, "index", vrpMatch.Groups["idx"].Value);
        EnrichInterfaceAndPeer(tags, message);
        EnrichByKeyValues(tags, message);

        entry = new ParsedLogEntry(
            timestamp,
            severity,
            "Huawei",
            parser,
            eventCode,
            message,
            hostname,
            sourceIp,
            tags);
        return true;
    }

    private static LogSeverity ParseSeverity(string severityRaw, string line)
    {
        if (int.TryParse(severityRaw, out var severityCode))
        {
            return LogParsingUtilities.SyslogSeverityToLevel(severityCode);
        }

        if (LogParsingUtilities.TryExtractSyslogPriority(line, out var priority))
        {
            return LogParsingUtilities.SyslogSeverityToLevel(priority % 8);
        }

        return LogParsingUtilities.ResolveSeverityByKeywords(line);
    }

    private static void EnrichInterfaceAndPeer(Dictionary<string, string> tags, string message)
    {
        var interfaceMatch = InterfaceRegex.Match(message);
        if (interfaceMatch.Success)
        {
            LogParsingUtilities.AddTagIfValue(tags, "interface", interfaceMatch.Groups["iface"].Value);
        }

        var peerMatch = PeerRegex.Match(message);
        if (peerMatch.Success)
        {
            LogParsingUtilities.AddTagIfValue(tags, "peer_ip", peerMatch.Groups["peer"].Value);
        }
    }

    private static void EnrichByKeyValues(Dictionary<string, string> tags, string message)
    {
        foreach (Match match in KeyValueRegex.Matches(message))
        {
            var key = match.Groups["key"].Value.Trim().ToLowerInvariant();
            var value = match.Groups["value"].Value.Trim();
            if (key.Length == 0 || value.Length == 0)
            {
                continue;
            }

            var normalizedKey = key switch
            {
                "ifname" => "interface",
                "vpn-instance" => "vrf",
                _ => key
            };

            LogParsingUtilities.AddTagIfValue(tags, normalizedKey, value);
        }
    }
}
