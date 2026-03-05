namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class VirtualMachine
{
    public VirtualMachine(
        Guid id,
        string name,
        string cluster,
        Guid regionId,
        int cpu,
        int memoryGb,
        string status,
        Guid? providerId,
        Guid? primaryIpId)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(cluster)) throw new ArgumentException("Cluster is required.", nameof(cluster));
        if (regionId == Guid.Empty) throw new ArgumentException("Region id is required.", nameof(regionId));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Name = name.Trim();
        Cluster = cluster.Trim();
        RegionId = regionId;
        Cpu = Math.Max(1, cpu);
        MemoryGb = Math.Max(1, memoryGb);
        Status = string.IsNullOrWhiteSpace(status) ? "running" : status.Trim();
        ProviderId = providerId;
        PrimaryIpId = primaryIpId;
    }

    public Guid Id { get; }

    public string Name { get; }

    public string Cluster { get; }

    public Guid RegionId { get; }

    public int Cpu { get; }

    public int MemoryGb { get; }

    public string Status { get; }

    public Guid? ProviderId { get; }

    public Guid? PrimaryIpId { get; }
}
