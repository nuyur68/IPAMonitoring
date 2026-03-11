using System.Text.RegularExpressions;
using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal sealed class WindowsEventLogParser : ILogVendorParser
{
    private static readonly Regex EventIdRegex = new(
        @"\b(?:eventid|event_id)\s*(?:=|:)\s*(?<id>\d{3,6})\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex LevelRegex = new(
        @"\b(?:level|severity)\s*(?:=|:)\s*(?<level>[a-zA-Z]+)\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex HostRegex = new(
        @"\b(?:computer|host|hostname)\s*(?:=|:)\s*(?<host>[a-zA-Z0-9._\-]+)\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex IpRegex = new(
        @"\b(?:ip(?:address)?|source(?:network)?address)\s*(?:=|:)\s*(?<ip>(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d))\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly Regex ChannelRegex = new(
        @"\b(?:channel|logname)\s*(?:=|:)\s*(?<channel>[a-zA-Z0-9\-_./]+)\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly string[] Hints =
    [
        "EVENTID=",
        "WINEVENTLOG",
        "MICROSOFT-WINDOWS",
        "SECURITY-AUDITING",
        "LOGNAME="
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
        var eventId = ResolveEventId(line);
        var channel = ResolveChannel(line);
        var eventCode = string.IsNullOrWhiteSpace(eventId) ? "EVENTLOG:N/A" : $"EVENTLOG:{eventId}";
        var parser = ResolveParser(channel, eventId);
        var severity = ResolveSeverity(line);
        var hostname = ResolveHostname(source, line);
        var sourceIp = ResolveIp(line);

        var tags = LogParsingUtilities.BuildBaseTags(
            source,
            "Windows",
            parser,
            eventCode,
            severity,
            hostname,
            sourceIp);

        LogParsingUtilities.AddTagIfValue(tags, "event_id", eventId);
        LogParsingUtilities.AddTagIfValue(tags, "channel", channel);

        entry = new ParsedLogEntry(
            timestamp,
            severity,
            "Windows",
            parser,
            eventCode,
            line,
            hostname,
            sourceIp,
            tags);

        return true;
    }

    private static string? ResolveEventId(string line)
    {
        var eventIdMatch = EventIdRegex.Match(line);
        return eventIdMatch.Success ? eventIdMatch.Groups["id"].Value : null;
    }

    private static string ResolveParser(string? channel, string? eventId)
    {
        if (eventId is "4624" or "4625" or "4634" or "4672" or "4688" or "4720" or "4726" or "1102")
        {
            return "windows-security";
        }

        if (eventId is "4103" or "4104")
        {
            return "windows-powershell";
        }

        if (!string.IsNullOrWhiteSpace(channel))
        {
            if (channel.Contains("security", StringComparison.OrdinalIgnoreCase))
            {
                return "windows-security";
            }

            if (channel.Contains("system", StringComparison.OrdinalIgnoreCase))
            {
                return "windows-system";
            }

            if (channel.Contains("powershell", StringComparison.OrdinalIgnoreCase))
            {
                return "windows-powershell";
            }
        }

        return "windows-eventlog";
    }

    private static LogSeverity ResolveSeverity(string line)
    {
        var levelMatch = LevelRegex.Match(line);
        if (levelMatch.Success)
        {
            var level = levelMatch.Groups["level"].Value.Trim().ToLowerInvariant();
            return level switch
            {
                "critical" => LogSeverity.Critical,
                "error" => LogSeverity.Error,
                "warning" => LogSeverity.Warning,
                "information" or "info" or "notice" => LogSeverity.Information,
                "verbose" or "debug" => LogSeverity.Debug,
                _ => LogParsingUtilities.ResolveSeverityByKeywords(line, LogSeverity.Information)
            };
        }

        return LogParsingUtilities.ResolveSeverityByKeywords(line, LogSeverity.Information);
    }

    private static string? ResolveHostname(string source, string line)
    {
        var hostMatch = HostRegex.Match(line);
        if (hostMatch.Success)
        {
            return hostMatch.Groups["host"].Value;
        }

        return LogParsingUtilities.ExtractHostname(source, line);
    }

    private static string? ResolveIp(string line)
    {
        var ipMatch = IpRegex.Match(line);
        if (ipMatch.Success)
        {
            return ipMatch.Groups["ip"].Value;
        }

        return LogParsingUtilities.ExtractFirstIp(line);
    }

    private static string? ResolveChannel(string line)
    {
        var match = ChannelRegex.Match(line);
        return match.Success ? match.Groups["channel"].Value : null;
    }
}
