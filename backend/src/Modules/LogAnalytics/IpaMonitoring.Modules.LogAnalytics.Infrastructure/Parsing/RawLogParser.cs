namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal static class RawLogParser
{
    private static readonly ILogVendorParser[] Parsers =
    [
        new CiscoLogParser(),
        new HuaweiLogParser(),
        new FortinetLogParser(),
        new PaloAltoLogParser(),
        new JuniperLogParser(),
        new MikroTikLogParser(),
        new WindowsEventLogParser(),
        new LinuxSyslogParser(),
        new CefLogParser(),
        new JsonLogParser(),
        new GenericSyslogParser()
    ];

    public static ParsedLogEntry Parse(
        string source,
        string rawLine,
        DateTimeOffset fallbackTimestamp,
        string? vendorHint = null)
    {
        var hasVendorHint = !string.IsNullOrWhiteSpace(vendorHint);
        if (hasVendorHint)
        {
            foreach (var parser in Parsers.Where(parser => IsPreferredParser(vendorHint!, parser)))
            {
                if (parser.TryParse(source, rawLine, fallbackTimestamp, out var preferredResult))
                {
                    return preferredResult;
                }
            }
        }

        foreach (var parser in Parsers)
        {
            if (hasVendorHint && IsPreferredParser(vendorHint!, parser))
            {
                continue;
            }

            if (parser.TryParse(source, rawLine, fallbackTimestamp, out var parsed))
            {
                return parsed;
            }
        }

        // Defensive fallback, though GenericSyslogParser should always parse.
        return new ParsedLogEntry(
            fallbackTimestamp,
            Domain.Enums.LogSeverity.Information,
            "Generic",
            "generic-line",
            "N/A",
            rawLine.Trim(),
            null,
            null,
            new Dictionary<string, string>
            {
                ["source"] = source,
                ["vendor"] = "Generic",
                ["parser"] = "generic-line",
                ["event_code"] = "N/A",
                ["severity"] = Domain.Enums.LogSeverity.Information.ToString()
            });
    }

    private static bool IsPreferredParser(string vendorHint, ILogVendorParser parser)
    {
        var hint = vendorHint.Trim().ToLowerInvariant();

        if (hint.Contains("cisco", StringComparison.Ordinal))
        {
            return parser is CiscoLogParser;
        }

        if (hint.Contains("huawei", StringComparison.Ordinal))
        {
            return parser is HuaweiLogParser;
        }

        if (hint.Contains("fortinet", StringComparison.Ordinal) || hint.Contains("fortigate", StringComparison.Ordinal))
        {
            return parser is FortinetLogParser;
        }

        if (hint.Contains("palo", StringComparison.Ordinal) || hint.Contains("pan", StringComparison.Ordinal))
        {
            return parser is PaloAltoLogParser;
        }

        if (hint.Contains("juniper", StringComparison.Ordinal) || hint.Contains("junos", StringComparison.Ordinal))
        {
            return parser is JuniperLogParser;
        }

        if (hint.Contains("mikrotik", StringComparison.Ordinal) || hint.Contains("routeros", StringComparison.Ordinal))
        {
            return parser is MikroTikLogParser;
        }

        if (hint.Contains("windows", StringComparison.Ordinal) || hint.Contains("eventlog", StringComparison.Ordinal))
        {
            return parser is WindowsEventLogParser;
        }

        if (hint.Contains("linux", StringComparison.Ordinal) || hint.Contains("syslog", StringComparison.Ordinal))
        {
            return parser is LinuxSyslogParser;
        }

        if (hint.Contains("cef", StringComparison.Ordinal))
        {
            return parser is CefLogParser;
        }

        if (hint.Contains("json", StringComparison.Ordinal))
        {
            return parser is JsonLogParser;
        }

        return false;
    }
}
