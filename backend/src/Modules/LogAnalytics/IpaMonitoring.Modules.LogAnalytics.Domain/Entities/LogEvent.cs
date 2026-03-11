using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Domain.Entities;

public sealed class LogEvent
{
    public LogEvent(
        Guid id,
        DateTimeOffset timestamp,
        string source,
        LogSeverity severity,
        string vendor,
        string parser,
        string eventCode,
        string? hostname,
        string? deviceIp,
        string message,
        LogCorrelationInfo correlation,
        LogAiInsight aiInsight,
        IReadOnlyDictionary<string, string>? tags = null)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            throw new ArgumentException("Source cannot be empty.", nameof(source));
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("Message cannot be empty.", nameof(message));
        }

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Timestamp = timestamp;
        Source = source.Trim();
        Severity = severity;
        Vendor = string.IsNullOrWhiteSpace(vendor) ? "unknown" : vendor.Trim();
        Parser = string.IsNullOrWhiteSpace(parser) ? "generic" : parser.Trim();
        EventCode = string.IsNullOrWhiteSpace(eventCode) ? "N/A" : eventCode.Trim();
        Hostname = string.IsNullOrWhiteSpace(hostname) ? null : hostname.Trim();
        DeviceIp = string.IsNullOrWhiteSpace(deviceIp) ? null : deviceIp.Trim();
        Message = message.Trim();
        Correlation = correlation;
        AiInsight = aiInsight;
        Tags = tags ?? new Dictionary<string, string>();
    }

    public Guid Id { get; }

    public DateTimeOffset Timestamp { get; }

    public string Source { get; }

    public LogSeverity Severity { get; }

    public string Vendor { get; }

    public string Parser { get; }

    public string EventCode { get; }

    public string? Hostname { get; }

    public string? DeviceIp { get; }

    public string Message { get; }

    public LogCorrelationInfo Correlation { get; }

    public LogAiInsight AiInsight { get; }

    public IReadOnlyDictionary<string, string> Tags { get; }
}
