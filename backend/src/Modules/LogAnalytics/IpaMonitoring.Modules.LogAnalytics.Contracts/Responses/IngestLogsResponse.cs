namespace IpaMonitoring.Modules.LogAnalytics.Contracts.Responses;

public sealed record IngestLogsResponse(Guid BatchId, string Status, int Received);
