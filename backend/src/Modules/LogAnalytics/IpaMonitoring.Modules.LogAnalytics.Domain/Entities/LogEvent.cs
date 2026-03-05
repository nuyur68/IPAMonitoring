using IpaMonitoring.Modules.LogAnalytics.Domain.Enums;

namespace IpaMonitoring.Modules.LogAnalytics.Domain.Entities;

public sealed class LogEvent
{
    public LogEvent(
        Guid id,
        DateTimeOffset timestamp,
        string source,
        LogSeverity severity,
        string message,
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
        Message = message.Trim();
        Tags = tags ?? new Dictionary<string, string>();
    }

    public Guid Id { get; }

    public DateTimeOffset Timestamp { get; }

    public string Source { get; }

    public LogSeverity Severity { get; }

    public string Message { get; }

    public IReadOnlyDictionary<string, string> Tags { get; }
}
