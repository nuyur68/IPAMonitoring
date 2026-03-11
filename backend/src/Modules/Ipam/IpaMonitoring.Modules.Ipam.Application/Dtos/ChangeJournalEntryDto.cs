namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record ChangeJournalEntryDto(
    Guid Id,
    DateTimeOffset HappenedAt,
    string UserLogin,
    string UserFullName,
    string Action,
    string Resource,
    Guid? EntityId,
    string EntityName);
