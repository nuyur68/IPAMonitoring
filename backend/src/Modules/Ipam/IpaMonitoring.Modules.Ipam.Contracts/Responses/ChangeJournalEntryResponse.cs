namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record ChangeJournalEntryResponse(
    Guid Id,
    DateTimeOffset HappenedAt,
    string UserLogin,
    string UserFullName,
    string Action,
    string Resource,
    Guid? EntityId,
    string EntityName);
