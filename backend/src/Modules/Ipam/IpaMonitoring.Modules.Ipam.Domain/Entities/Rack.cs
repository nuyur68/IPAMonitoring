namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class Rack
{
    public Rack(
        Guid id,
        string name,
        Guid regionId,
        string row,
        int capacityUnits,
        int occupiedUnits)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        if (regionId == Guid.Empty) throw new ArgumentException("Region id is required.", nameof(regionId));
        if (string.IsNullOrWhiteSpace(row)) throw new ArgumentException("Row is required.", nameof(row));
        if (capacityUnits <= 0) throw new ArgumentOutOfRangeException(nameof(capacityUnits));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Name = name.Trim();
        RegionId = regionId;
        Row = row.Trim();
        CapacityUnits = capacityUnits;
        OccupiedUnits = Math.Clamp(occupiedUnits, 0, capacityUnits);
    }

    public Guid Id { get; }

    public string Name { get; }

    public Guid RegionId { get; }

    public string Row { get; }

    public int CapacityUnits { get; }

    public int OccupiedUnits { get; }

    public int FreeUnits => CapacityUnits - OccupiedUnits;
}
