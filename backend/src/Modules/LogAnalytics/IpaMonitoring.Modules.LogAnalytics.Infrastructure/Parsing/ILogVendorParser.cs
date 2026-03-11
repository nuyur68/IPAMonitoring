namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal interface ILogVendorParser
{
    bool TryParse(string source, string rawLine, DateTimeOffset fallbackTimestamp, out ParsedLogEntry entry);
}
