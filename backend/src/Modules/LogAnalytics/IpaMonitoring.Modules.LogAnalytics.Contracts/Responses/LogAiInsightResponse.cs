namespace IpaMonitoring.Modules.LogAnalytics.Contracts.Responses;

public sealed record LogAiInsightResponse(
    string Category,
    string Summary,
    string RecommendedAction,
    double Confidence,
    string Model);
