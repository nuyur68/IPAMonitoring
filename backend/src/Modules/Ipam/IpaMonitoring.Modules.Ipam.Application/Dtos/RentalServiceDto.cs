namespace IpaMonitoring.Modules.Ipam.Application.Dtos;

public sealed record RentalServiceDto(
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
