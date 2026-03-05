namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class Provider
{
    public Provider(Guid id, string name, string serviceType, string contactEmail, string phone)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Name = name.Trim();
        ServiceType = string.IsNullOrWhiteSpace(serviceType) ? "network" : serviceType.Trim();
        ContactEmail = string.IsNullOrWhiteSpace(contactEmail) ? "n/a" : contactEmail.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? "n/a" : phone.Trim();
    }

    public Guid Id { get; }

    public string Name { get; }

    public string ServiceType { get; }

    public string ContactEmail { get; }

    public string Phone { get; }
}
