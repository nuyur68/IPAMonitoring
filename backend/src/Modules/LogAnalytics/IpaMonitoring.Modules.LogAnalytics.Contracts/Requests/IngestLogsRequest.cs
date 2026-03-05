namespace IpaMonitoring.Modules.LogAnalytics.Contracts.Requests;

public sealed record IngestLogsRequest(string Source, IReadOnlyCollection<string> Lines);
