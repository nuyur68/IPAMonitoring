namespace IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

public sealed record IngestionResultDto(int Received, int Parsed, int Stored, int Dropped);
