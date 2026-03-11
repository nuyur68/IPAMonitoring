namespace IpaMonitoring.Modules.LogAnalytics.Infrastructure.Options;

public sealed class LogAiOptions
{
    public const string SectionName = "LogAnalytics:AI";

    public bool Enabled { get; init; } = true;

    public string Provider { get; init; } = "heuristic";

    public string Endpoint { get; init; } = "https://api.openai.com/v1/chat/completions";

    public string ApiKey { get; init; } = string.Empty;

    public string Model { get; init; } = "gpt-4.1-mini";

    public double Temperature { get; init; } = 0.1;

    public int MaxTokens { get; init; } = 350;
}
