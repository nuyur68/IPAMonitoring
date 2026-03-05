namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record RentalServiceResponse(
    Guid Id,
    string ServiceName,
    Guid ProviderId,
    string ProviderName,
    Guid RegionId,
    string RegionName,
    string ContractNumber,
    decimal MonthlyCost,
    string Currency,
    DateTimeOffset ContractDueDate);
