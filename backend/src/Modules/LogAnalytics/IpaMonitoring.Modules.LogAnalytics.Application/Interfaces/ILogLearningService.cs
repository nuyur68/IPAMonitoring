using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

namespace IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;

public interface ILogLearningService
{
    Task<LogLearnedPatternDto?> TryMatchAsync(
        string message,
        string vendor,
        string parser,
        CancellationToken cancellationToken = default);

    Task SaveFeedbackAsync(LogFeedbackDto feedback, CancellationToken cancellationToken = default);
}
