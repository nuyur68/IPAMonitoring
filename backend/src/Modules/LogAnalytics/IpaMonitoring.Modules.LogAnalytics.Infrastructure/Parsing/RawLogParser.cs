using IpaMonitoring.Modules.LogAnalytics.Domain.Entities;
using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal static class RawLogParser
{
    public static LogEvent Parse(string source, string rawLine, DateTimeOffset fallbackTimestamp)
    {
        var line = rawLine.Trim();
        var severity = ResolveSeverity(line);
        var timestamp = ExtractTimestamp(line, fallbackTimestamp);
        var tags = new Dictionary<string, string>
        {
            ["source"] = source,
            ["severity"] = severity.ToString()
        };

        return new LogEvent(
            Guid.NewGuid(),
            timestamp,
            source,
            severity,
            line,
            tags);
    }

    private static DateTimeOffset ExtractTimestamp(string line, DateTimeOffset fallbackTimestamp)
    {
        var firstToken = line.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(firstToken) && DateTimeOffset.TryParse(firstToken, out var parsed))
        {
            return parsed;
        }

        return fallbackTimestamp;
    }

    private static LogSeverity ResolveSeverity(string line)
    {
        var uppercase = line.ToUpperInvariant();

        if (uppercase.Contains("CRITICAL") || uppercase.Contains("FATAL"))
        {
            return LogSeverity.Critical;
        }

        if (uppercase.Contains("ERROR") || uppercase.Contains("EXCEPTION"))
        {
            return LogSeverity.Error;
        }

        if (uppercase.Contains("WARN"))
        {
            return LogSeverity.Warning;
        }

        if (uppercase.Contains("DEBUG") || uppercase.Contains("TRACE"))
        {
            return LogSeverity.Debug;
        }

        return LogSeverity.Information;
    }
}
