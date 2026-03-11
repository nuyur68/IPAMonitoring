namespace IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

public sealed record LogFeedbackDto(
    Guid? EventId,
    string Message,
    string Vendor,
    string Parser,
    string CorrectedCategory,
    string? CorrectedSummary,
    string? CorrectedDeviceId,
    string? CorrectedDeviceName,
    string? UserLogin,
    string? UserFullName);
