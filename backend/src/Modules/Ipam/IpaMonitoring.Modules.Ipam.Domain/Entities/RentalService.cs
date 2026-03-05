namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class RentalService
{
    public RentalService(
        Guid id,
        string serviceName,
        Guid providerId,
        Guid regionId,
        string contractNumber,
        decimal monthlyCost,
        string currency,
        DateTimeOffset contractDueDate)
    {
        if (string.IsNullOrWhiteSpace(serviceName)) throw new ArgumentException("Service name is required.", nameof(serviceName));
        if (providerId == Guid.Empty) throw new ArgumentException("Provider id is required.", nameof(providerId));
        if (regionId == Guid.Empty) throw new ArgumentException("Region id is required.", nameof(regionId));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        ServiceName = serviceName.Trim();
        ProviderId = providerId;
        RegionId = regionId;
        ContractNumber = string.IsNullOrWhiteSpace(contractNumber) ? "N/A" : contractNumber.Trim();
        MonthlyCost = Math.Max(0, monthlyCost);
        Currency = string.IsNullOrWhiteSpace(currency) ? "RUB" : currency.Trim().ToUpperInvariant();
        ContractDueDate = contractDueDate;
    }

    public Guid Id { get; }

    public string ServiceName { get; }

    public Guid ProviderId { get; }

    public Guid RegionId { get; }

    public string ContractNumber { get; }

    public decimal MonthlyCost { get; }

    public string Currency { get; }

    public DateTimeOffset ContractDueDate { get; }
}
