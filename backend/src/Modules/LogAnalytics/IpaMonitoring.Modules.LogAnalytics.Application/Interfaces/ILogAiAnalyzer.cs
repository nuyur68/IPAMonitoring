using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

namespace IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;

public interface ILogAiAnalyzer
{
    Task<LogAiInsightDto> AnalyzeAsync(
        LogAiAnalyzeInputDto input,
        CancellationToken cancellationToken = default);
}
