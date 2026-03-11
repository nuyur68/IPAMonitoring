namespace IpaMonitoring.Modules.LogAnalytics.Contracts.Requests;

public sealed record SubmitLogFeedbackRequest(
    Guid? EventId,
    string Message,
    string Vendor,
    string Parser,
    string CorrectedCategory,
    string? CorrectedSummary,
    string? CorrectedDeviceId,
    string? CorrectedDeviceName);
