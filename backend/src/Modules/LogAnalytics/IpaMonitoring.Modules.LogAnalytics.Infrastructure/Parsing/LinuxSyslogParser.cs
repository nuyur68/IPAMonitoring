using System.Text.RegularExpressions;
using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal sealed class LinuxSyslogParser : ILogVendorParser
{
    private static readonly Regex ProcessRegex = new(
        @"^(?:<\d{1,3}>)?(?:\d{4}-\d{2}-\d{2}[T\s]\d{2}:\d{2}:\d{2}(?:\.\d+)?(?:Z|[+\-]\d{2}:\d{2})?\s+)?(?:[A-Z][a-z]{2}\s+\d{1,2}\s+\d{2}:\d{2}:\d{2}\s+)?(?<host>\S+)\s+(?<proc>[a-zA-Z0-9_.\-\/]+)(?:\[(?<pid>\d+)\])?:\s*(?<msg>.+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex UserRegex = new(
        @"\bfor\s+(?:invalid user\s+)?(?<user>[a-zA-Z0-9_.\-]+)\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    private static readonly string[] Hints =
    [
        "SSHD[",
        "SUDO:",
        "KERNEL:",
        "SYSTEMD[",
        "CRON[",
        "RSYSLOGD"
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
        var processMatch = ProcessRegex.Match(line);
        var process = processMatch.Success ? processMatch.Groups["proc"].Value : "syslog";
        var message = processMatch.Success ? processMatch.Groups["msg"].Value : line;
        var host = processMatch.Success ? processMatch.Groups["host"].Value : null;
        var pid = processMatch.Success ? processMatch.Groups["pid"].Value : null;
        var parser = ResolveParser(process);
        var eventCode = ResolveEventCode(process, message);
        var severity = ResolveSeverity(process, message);
        var hostname = LogParsingUtilities.ExtractHostname(source, line) ?? host;
        var sourceIp = LogParsingUtilities.ExtractFirstIp(message) ?? LogParsingUtilities.ExtractFirstIp(line);

        var tags = LogParsingUtilities.BuildBaseTags(
            source,
            "Linux",
            parser,
            eventCode,
            severity,
            hostname,
            sourceIp);

        LogParsingUtilities.AddTagIfValue(tags, "process", process);
        LogParsingUtilities.AddTagIfValue(tags, "pid", pid);
        LogParsingUtilities.AddTagIfValue(tags, "user", ExtractUser(message));

        entry = new ParsedLogEntry(
            timestamp,
            severity,
            "Linux",
            parser,
            eventCode,
            message,
            hostname,
            sourceIp,
            tags);
        return true;
    }

    private static string ResolveParser(string process)
    {
        if (process.Contains("sshd", StringComparison.OrdinalIgnoreCase)
            || process.Contains("sudo", StringComparison.OrdinalIgnoreCase))
        {
            return "linux-auth";
        }

        if (process.Contains("kernel", StringComparison.OrdinalIgnoreCase))
        {
            return "linux-kernel";
        }

        if (process.Contains("systemd", StringComparison.OrdinalIgnoreCase))
        {
            return "linux-systemd";
        }

        return "linux-syslog";
    }

    private static string ResolveEventCode(string process, string message)
    {
        if (process.Contains("sshd", StringComparison.OrdinalIgnoreCase))
        {
            if (message.Contains("Failed password", StringComparison.OrdinalIgnoreCase))
            {
                return "SSHD:FAILED_PASSWORD";
            }

            if (message.Contains("Accepted password", StringComparison.OrdinalIgnoreCase)
                || message.Contains("Accepted publickey", StringComparison.OrdinalIgnoreCase))
            {
                return "SSHD:LOGIN_SUCCESS";
            }
        }

        if (process.Contains("sudo", StringComparison.OrdinalIgnoreCase)
            && message.Contains("COMMAND=", StringComparison.OrdinalIgnoreCase))
        {
            return "SUDO:COMMAND_EXECUTION";
        }

        if (process.Contains("kernel", StringComparison.OrdinalIgnoreCase))
        {
            if (message.Contains("link is down", StringComparison.OrdinalIgnoreCase))
            {
                return "KERNEL:LINK_DOWN";
            }

            if (message.Contains("link is up", StringComparison.OrdinalIgnoreCase))
            {
                return "KERNEL:LINK_UP";
            }
        }

        return LogParsingUtilities.NormalizeEventCode($"{process}:EVENT");
    }

    private static LogSeverity ResolveSeverity(string process, string message)
    {
        if (process.Contains("sshd", StringComparison.OrdinalIgnoreCase)
            && message.Contains("Failed password", StringComparison.OrdinalIgnoreCase))
        {
            return LogSeverity.Warning;
        }

        if (process.Contains("kernel", StringComparison.OrdinalIgnoreCase)
            && message.Contains("link is down", StringComparison.OrdinalIgnoreCase))
        {
            return LogSeverity.Warning;
        }

        return LogParsingUtilities.ResolveSeverityByKeywords(message, LogSeverity.Information);
    }

    private static string? ExtractUser(string message)
    {
        var userMatch = UserRegex.Match(message);
        return userMatch.Success ? userMatch.Groups["user"].Value : null;
    }
}
