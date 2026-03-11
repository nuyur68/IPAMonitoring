using System.Text.RegularExpressions;
using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal sealed class CiscoLogParser : ILogVendorParser
{
    private static readonly Regex CiscoClassicRegex = new(
        @"%(?<facility>[A-Z0-9_/\-]+)-(?<sev>[0-7])-(?<mnemonic>[A-Z0-9_]+):\s*(?<msg>.+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex CiscoAsaRegex = new(
        @"%ASA-(?<sev>[0-7])-(?<code>\d{6}):\s*(?<msg>.+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex AsaFlowRegex = new(
        @"(?<action>Deny|Permit|Built|Teardown)\s+(?<proto>[a-zA-Z0-9\-_]+)\s+src\s+(?<srcZone>[^\s:]+):(?<srcIp>(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d))/(?<srcPort>\d+)\s+dst\s+(?<dstZone>[^\s:]+):(?<dstIp>(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d))/(?<dstPort>\d+)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex InterfaceRegex = new(
        @"\b(?<iface>(?:Gi|Te|Fa|Hu|Eth|Po|Port-channel|Vlan|Loopback|Tunnel|GigabitEthernet|TenGigabitEthernet|Ethernet)\S+)\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex NeighborRegex = new(
        @"\b(?:neighbor|peer)\s+(?<peer>(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d))\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex UserRegex = new(
        @"\b(?:user|username)\s*[:=]\s*(?<user>[a-zA-Z0-9_.\\\-]+)\b|\bfor\s+user\s+'(?<userQuoted>[^']+)'\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly string[] VendorHints =
    [
        "%ASA-",
        "%LINK-",
        "%LINEPROTO-",
        "%BGP-",
        "%OSPF-",
        "%FTD-",
        "%FIREPOWER-",
        "FPR-",
        "CISCO",
        "IOS-XE",
        "NX-OS",
        "FIREPOWER"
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

        if (CiscoAsaRegex.Match(line) is { Success: true } asaMatch)
        {
            var severity = ParseSeverity(asaMatch.Groups["sev"].Value, line);
            var asaCode = asaMatch.Groups["code"].Value;
            var message = asaMatch.Groups["msg"].Value.Trim();
            var eventCode = $"ASA-{asaCode}";

            var tags = LogParsingUtilities.BuildBaseTags(
                source,
                "Cisco",
                "cisco-asa",
                eventCode,
                severity,
                hostname,
                sourceIp);

            LogParsingUtilities.AddTagIfValue(tags, "facility", "ASA");
            LogParsingUtilities.AddTagIfValue(tags, "asa_code", asaCode);
            EnrichInterfaceAndPeer(tags, message);
            EnrichSecurityFlow(tags, message);
            EnrichUser(tags, message);

            entry = new ParsedLogEntry(
                timestamp,
                severity,
                "Cisco",
                "cisco-asa",
                eventCode,
                message,
                hostname,
                sourceIp,
                tags);
            return true;
        }

        if (CiscoClassicRegex.Match(line) is { Success: true } classicMatch)
        {
            var facility = classicMatch.Groups["facility"].Value.Trim().ToUpperInvariant();
            var mnemonic = classicMatch.Groups["mnemonic"].Value.Trim().ToUpperInvariant();
            var severity = ParseSeverity(classicMatch.Groups["sev"].Value, line);
            var message = classicMatch.Groups["msg"].Value.Trim();
            var eventCode = LogParsingUtilities.NormalizeEventCode($"{facility}:{mnemonic}");
            var parser = ResolveCiscoParserByFacility(facility);

            var tags = LogParsingUtilities.BuildBaseTags(
                source,
                "Cisco",
                parser,
                eventCode,
                severity,
                hostname,
                sourceIp);

            LogParsingUtilities.AddTagIfValue(tags, "facility", facility);
            LogParsingUtilities.AddTagIfValue(tags, "mnemonic", mnemonic);
            EnrichInterfaceAndPeer(tags, message);
            EnrichSecurityFlow(tags, message);
            EnrichUser(tags, message);

            entry = new ParsedLogEntry(
                timestamp,
                severity,
                "Cisco",
                parser,
                eventCode,
                message,
                hostname,
                sourceIp,
                tags);
            return true;
        }

        return false;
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

    private static string ResolveCiscoParserByFacility(string facility)
    {
        return facility switch
        {
            "ASA" => "cisco-asa",
            "BGP" or "ROUTING" => "cisco-routing",
            "OSPF" => "cisco-ospf",
            "LINK" or "LINEPROTO" or "ETHPORT" => "cisco-interface",
            "SEC_LOGIN" or "SEC" => "cisco-security",
            "FTD" or "FIREPOWER" => "cisco-security",
            "WEBVPN" => "cisco-vpn",
            _ => "cisco-syslog"
        };
    }

    private static void EnrichInterfaceAndPeer(Dictionary<string, string> tags, string message)
    {
        var interfaceMatch = InterfaceRegex.Match(message);
        if (interfaceMatch.Success)
        {
            LogParsingUtilities.AddTagIfValue(tags, "interface", interfaceMatch.Groups["iface"].Value);
        }

        var peerMatch = NeighborRegex.Match(message);
        if (peerMatch.Success)
        {
            LogParsingUtilities.AddTagIfValue(tags, "peer_ip", peerMatch.Groups["peer"].Value);
        }
    }

    private static void EnrichSecurityFlow(Dictionary<string, string> tags, string message)
    {
        var flowMatch = AsaFlowRegex.Match(message);
        if (!flowMatch.Success)
        {
            return;
        }

        LogParsingUtilities.AddTagIfValue(tags, "action", flowMatch.Groups["action"].Value);
        LogParsingUtilities.AddTagIfValue(tags, "protocol", flowMatch.Groups["proto"].Value);
        LogParsingUtilities.AddTagIfValue(tags, "src_zone", flowMatch.Groups["srcZone"].Value);
        LogParsingUtilities.AddTagIfValue(tags, "src_ip", flowMatch.Groups["srcIp"].Value);
        LogParsingUtilities.AddTagIfValue(tags, "src_port", flowMatch.Groups["srcPort"].Value);
        LogParsingUtilities.AddTagIfValue(tags, "dst_zone", flowMatch.Groups["dstZone"].Value);
        LogParsingUtilities.AddTagIfValue(tags, "dst_ip", flowMatch.Groups["dstIp"].Value);
        LogParsingUtilities.AddTagIfValue(tags, "dst_port", flowMatch.Groups["dstPort"].Value);
    }

    private static void EnrichUser(Dictionary<string, string> tags, string message)
    {
        var userMatch = UserRegex.Match(message);
        if (!userMatch.Success)
        {
            return;
        }

        var user = userMatch.Groups["user"].Success
            ? userMatch.Groups["user"].Value
            : userMatch.Groups["userQuoted"].Value;
        LogParsingUtilities.AddTagIfValue(tags, "user", user);
    }
}
