namespace IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

public sealed record LogAiInsightDto(
    string Category,
    string Summary,
    string RecommendedAction,
    double Confidence,
    string Model);
