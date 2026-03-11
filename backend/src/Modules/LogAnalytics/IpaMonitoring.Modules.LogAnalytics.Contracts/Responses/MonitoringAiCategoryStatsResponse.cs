namespace IpaMonitoring.Modules.LogAnalytics.Contracts.Responses;

public sealed record MonitoringAiCategoryStatsResponse(
    string Category,
    int Count);
