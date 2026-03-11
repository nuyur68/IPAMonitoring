using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal sealed class GenericSyslogParser : ILogVendorParser
{
    public bool TryParse(string source, string rawLine, DateTimeOffset fallbackTimestamp, out ParsedLogEntry entry)
    {
        var line = rawLine.Trim();
        var timestamp = LogParsingUtilities.ExtractTimestamp(line, fallbackTimestamp);
        var severity = ResolveSeverity(line);
        var hostname = LogParsingUtilities.ExtractHostname(source, line);
        var sourceIp = LogParsingUtilities.ExtractFirstIp(line);

        var tags = LogParsingUtilities.BuildBaseTags(
            source,
            "Generic",
            "generic-syslog",
            "N/A",
            severity,
            hostname,
            sourceIp);

        entry = new ParsedLogEntry(
            timestamp,
            severity,
            "Generic",
            "generic-syslog",
            "N/A",
            line,
            hostname,
            sourceIp,
            tags);

        return true;
    }

    private static LogSeverity ResolveSeverity(string line)
    {
        if (LogParsingUtilities.TryExtractSyslogPriority(line, out var priority))
        {
            return LogParsingUtilities.SyslogSeverityToLevel(priority % 8);
        }

        return LogParsingUtilities.ResolveSeverityByKeywords(line, LogSeverity.Information);
    }
}
