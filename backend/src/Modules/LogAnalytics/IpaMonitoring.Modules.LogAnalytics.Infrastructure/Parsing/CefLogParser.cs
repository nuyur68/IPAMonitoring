using System.Globalization;
using System.Text.RegularExpressions;
using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Parsing;

internal sealed class CefLogParser : ILogVendorParser
{
    private static readonly Regex CefRegex = new(
        @"CEF:(?<version>\d+)\|(?<vendor>[^|]*)\|(?<product>[^|]*)\|(?<deviceVersion>[^|]*)\|(?<signature>[^|]*)\|(?<name>[^|]*)\|(?<severity>[^|]*)\|(?<extension>.*)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ExtensionKvRegex = new(
        @"(?<key>[a-zA-Z0-9_.\-]+)=(?<value>.*?)(?=\s+[a-zA-Z0-9_.\-]+=|$)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public bool TryParse(string source, string rawLine, DateTimeOffset fallbackTimestamp, out ParsedLogEntry entry)
    {
        entry = default!;

        var line = rawLine.Trim();
        if (!line.Contains("CEF:", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var cefMatch = CefRegex.Match(line);
        if (!cefMatch.Success)
        {
            return false;
        }

        var extension = cefMatch.Groups["extension"].Value;
        var extensionFields = ParseExtension(extension);
        var vendor = ResolveVendor(cefMatch.Groups["vendor"].Value);
        var product = cefMatch.Groups["product"].Value.Trim();
        var signature = cefMatch.Groups["signature"].Value.Trim();
        var name = cefMatch.Groups["name"].Value.Trim();
        var eventCode = BuildEventCode(signature, name);
        var severity = ResolveSeverity(cefMatch.Groups["severity"].Value, name);
        var timestamp = ResolveTimestamp(extensionFields, line, fallbackTimestamp);
        var hostname = ResolveHostname(source, extensionFields, line);
        var sourceIp = ResolveSourceIp(extensionFields, line);
        var parser = $"cef-{NormalizeSegment(vendor)}";

        var tags = LogParsingUtilities.BuildBaseTags(
            source,
            vendor,
            parser,
            eventCode,
            severity,
            hostname,
            sourceIp);

        LogParsingUtilities.AddTagIfValue(tags, "cef_version", cefMatch.Groups["version"].Value);
        LogParsingUtilities.AddTagIfValue(tags, "device_product", product);
        LogParsingUtilities.AddTagIfValue(tags, "signature_id", signature);
        LogParsingUtilities.AddTagIfValue(tags, "name", name);

        foreach (var (key, value) in extensionFields)
        {
            if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(value) || tags.ContainsKey(key))
            {
                continue;
            }

            tags[key] = value;
        }

        entry = new ParsedLogEntry(
            timestamp,
            severity,
            vendor,
            parser,
            eventCode,
            line,
            hostname,
            sourceIp,
            tags);
        return true;
    }

    private static Dictionary<string, string> ParseExtension(string extension)
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match match in ExtensionKvRegex.Matches(extension))
        {
            var key = match.Groups["key"].Value.Trim();
            var value = match.Groups["value"].Value.Trim();
            if (key.Length == 0 || value.Length == 0)
            {
                continue;
            }

            fields[key] = value;
        }

        return fields;
    }

    private static string ResolveVendor(string rawVendor)
    {
        var trimmed = rawVendor.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return "Generic-CEF";
        }

        if (trimmed.Contains("Palo", StringComparison.OrdinalIgnoreCase))
        {
            return "Palo Alto";
        }

        if (trimmed.Contains("Fortinet", StringComparison.OrdinalIgnoreCase))
        {
            return "Fortinet";
        }

        if (trimmed.Contains("Cisco", StringComparison.OrdinalIgnoreCase))
        {
            return "Cisco";
        }

        if (trimmed.Contains("Huawei", StringComparison.OrdinalIgnoreCase))
        {
            return "Huawei";
        }

        return trimmed;
    }

    private static string BuildEventCode(string signature, string name)
    {
        if (!string.IsNullOrWhiteSpace(signature))
        {
            return LogParsingUtilities.NormalizeEventCode($"CEF:{signature}");
        }

        if (!string.IsNullOrWhiteSpace(name))
        {
            return LogParsingUtilities.NormalizeEventCode($"CEF:{name}");
        }

        return "CEF:N/A";
    }

    private static LogSeverity ResolveSeverity(string rawSeverity, string name)
    {
        if (int.TryParse(rawSeverity.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var numeric))
        {
            return numeric switch
            {
                >= 9 => LogSeverity.Critical,
                >= 7 => LogSeverity.Error,
                >= 5 => LogSeverity.Warning,
                >= 3 => LogSeverity.Information,
                _ => LogSeverity.Debug
            };
        }

        return LogParsingUtilities.ResolveSeverityByKeywords($"{rawSeverity} {name}", LogSeverity.Information);
    }

    private static DateTimeOffset ResolveTimestamp(
        IReadOnlyDictionary<string, string> extensionFields,
        string line,
        DateTimeOffset fallbackTimestamp)
    {
        if (extensionFields.TryGetValue("rt", out var rt)
            && DateTimeOffset.TryParse(rt, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var parsed))
        {
            return parsed;
        }

        return LogParsingUtilities.ExtractTimestamp(line, fallbackTimestamp);
    }

    private static string? ResolveHostname(string source, IReadOnlyDictionary<string, string> extensionFields, string line)
    {
        if (extensionFields.TryGetValue("dvchost", out var host) && !string.IsNullOrWhiteSpace(host))
        {
            return host.Trim();
        }

        if (extensionFields.TryGetValue("dhost", out var dhost) && !string.IsNullOrWhiteSpace(dhost))
        {
            return dhost.Trim();
        }

        return LogParsingUtilities.ExtractHostname(source, line);
    }

    private static string? ResolveSourceIp(IReadOnlyDictionary<string, string> extensionFields, string line)
    {
        if (extensionFields.TryGetValue("src", out var srcIp) && !string.IsNullOrWhiteSpace(srcIp))
        {
            return srcIp.Trim();
        }

        if (extensionFields.TryGetValue("deviceAddress", out var deviceAddress) && !string.IsNullOrWhiteSpace(deviceAddress))
        {
            return deviceAddress.Trim();
        }

        return LogParsingUtilities.ExtractFirstIp(line);
    }

    private static string NormalizeSegment(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        var result = new char[normalized.Length];
        var index = 0;
        foreach (var symbol in normalized)
        {
            if ((symbol >= 'a' && symbol <= 'z') || (symbol >= '0' && symbol <= '9'))
            {
                result[index++] = symbol;
            }
            else if (symbol is ' ' or '_' or '-' or '.')
            {
                result[index++] = '-';
            }
        }

        return index == 0 ? "generic" : new string(result, 0, index).Trim('-');
    }
}
