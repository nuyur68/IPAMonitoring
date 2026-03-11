namespace IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

public sealed record LogLearnedPatternDto(
    string TemplateKey,
    string Category,
    string Summary,
    double Confidence,
    int HitCount);
