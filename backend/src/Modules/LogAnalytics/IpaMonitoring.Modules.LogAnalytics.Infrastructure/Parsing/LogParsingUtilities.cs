using System.Globalization;
using System.Text.RegularExpressions;
using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal static class LogParsingUtilities
{
    public static readonly Regex IpRegex = new(
        @"\b(?:(?:25[0-5]|2[0-4]\d|1?\d?\d)\.){3}(?:25[0-5]|2[0-4]\d|1?\d?\d)\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static readonly Regex HostRegex = new(
        @"\b([a-zA-Z0-9][a-zA-Z0-9\-]{1,62}(?:\.[a-zA-Z0-9\-]{1,63})*)\b",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex SyslogPriRegex = new(
        @"^<(?<pri>\d{1,3})>",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex IsoTimestampRegex = new(
        @"^(?:<\d{1,3}>)?(?<ts>\d{4}-\d{2}-\d{2}[T\s]\d{2}:\d{2}:\d{2}(?:\.\d+)?(?:Z|[+\-]\d{2}:\d{2})?)\s+(?<rest>.+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex BsdTimestampRegex = new(
        @"^(?:<\d{1,3}>)?(?<ts>[A-Z][a-z]{2}\s+\d{1,2}\s+\d{2}:\d{2}:\d{2})\s+(?<host>\S+)\s+(?<rest>.+)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static DateTimeOffset ExtractTimestamp(string line, DateTimeOffset fallbackTimestamp)
    {
        var isoMatch = IsoTimestampRegex.Match(line);
        if (isoMatch.Success)
        {
            var raw = isoMatch.Groups["ts"].Value;
            if (DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsedIso))
            {
                return parsedIso;
            }
        }

        var bsdMatch = BsdTimestampRegex.Match(line);
        if (bsdMatch.Success)
        {
            var ts = $"{DateTime.UtcNow.Year} {bsdMatch.Groups["ts"].Value}";
            if (DateTimeOffset.TryParse(ts, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsedBsd))
            {
                return parsedBsd;
            }
        }

        var firstToken = line.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(firstToken)
            && DateTimeOffset.TryParse(firstToken, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsedToken))
        {
            return parsedToken;
        }

        return fallbackTimestamp;
    }

    public static bool TryExtractSyslogPriority(string line, out int priority)
    {
        priority = 0;
        var match = SyslogPriRegex.Match(line);
        if (!match.Success)
        {
            return false;
        }

        return int.TryParse(match.Groups["pri"].Value, out priority);
    }

    public static LogSeverity SyslogSeverityToLevel(int severityCode)
    {
        return severityCode switch
        {
            0 or 1 => LogSeverity.Critical,
            2 or 3 => LogSeverity.Error,
            4 => LogSeverity.Warning,
            5 or 6 => LogSeverity.Information,
            _ => LogSeverity.Debug
        };
    }

    public static string? ExtractHostname(string source, string line)
    {
        var sourceCandidate = source.Trim();
        if (sourceCandidate.Length > 0 && !IpRegex.IsMatch(sourceCandidate))
        {
            return sourceCandidate;
        }

        var bsdMatch = BsdTimestampRegex.Match(line);
        if (bsdMatch.Success)
        {
            var host = bsdMatch.Groups["host"].Value.Trim();
            if (!string.IsNullOrWhiteSpace(host))
            {
                return host;
            }
        }

        var matches = HostRegex.Matches(line);
        foreach (Match match in matches)
        {
            var value = match.Value;
            if (value.Length < 3 || IpRegex.IsMatch(value))
            {
                continue;
            }

            if (value.Contains('-', StringComparison.Ordinal) || value.Contains('.', StringComparison.Ordinal))
            {
                return value;
            }
        }

        return null;
    }

    public static string? ExtractFirstIp(string line)
    {
        var match = IpRegex.Match(line);
        return match.Success ? match.Value : null;
    }

    public static LogSeverity ResolveSeverityByKeywords(string line, LogSeverity fallback = LogSeverity.Information)
    {
        var uppercase = line.ToUpperInvariant();

        if (ContainsAny(uppercase, "CRITICAL", "FATAL", "EMERG", "PANIC"))
        {
            return LogSeverity.Critical;
        }

        if (ContainsAny(uppercase, "ERROR", "EXCEPTION", "FAIL", "DENY", "DROP"))
        {
            return LogSeverity.Error;
        }

        if (ContainsAny(uppercase, "WARN", "ALERT"))
        {
            return LogSeverity.Warning;
        }

        if (ContainsAny(uppercase, "DEBUG", "TRACE"))
        {
            return LogSeverity.Debug;
        }

        return fallback;
    }

    public static Dictionary<string, string> BuildBaseTags(
        string source,
        string vendor,
        string parser,
        string eventCode,
        LogSeverity severity,
        string? hostname,
        string? sourceIp)
    {
        var tags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["source"] = source,
            ["vendor"] = vendor,
            ["parser"] = parser,
            ["event_code"] = eventCode,
            ["severity"] = severity.ToString()
        };

        if (!string.IsNullOrWhiteSpace(hostname))
        {
            tags["hostname"] = hostname;
        }

        if (!string.IsNullOrWhiteSpace(sourceIp))
        {
            tags["source_ip"] = sourceIp;
        }

        return tags;
    }

    public static void AddTagIfValue(Dictionary<string, string> tags, string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        tags[key] = value.Trim();
    }

    public static string NormalizeEventCode(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? "N/A" : value.Trim().ToUpperInvariant();
    }

    private static bool ContainsAny(string value, params string[] probes)
    {
        return probes.Any(value.Contains);
    }
}
