namespace IpaMonitoring.Modules.LogAnalytics.Domain.Entities;

public sealed record LogAiInsight(
    string Category,
    string Summary,
    string RecommendedAction,
    double Confidence,
    string Model);
