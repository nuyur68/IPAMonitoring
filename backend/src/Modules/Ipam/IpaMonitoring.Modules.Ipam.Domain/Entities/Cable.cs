namespace IpaMonitoring.Modules.Ipam.Domain.Entities;

public sealed class Cable
{
    public Cable(
        Guid id,
        string label,
        string sourceDevice,
        string sourcePort,
        string targetDevice,
        string targetPort,
        string medium,
        decimal lengthMeters,
        string status)
    {
        if (string.IsNullOrWhiteSpace(label)) throw new ArgumentException("Label is required.", nameof(label));

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Label = label.Trim();
        SourceDevice = sourceDevice.Trim();
        SourcePort = sourcePort.Trim();
        TargetDevice = targetDevice.Trim();
        TargetPort = targetPort.Trim();
        Medium = medium.Trim();
        LengthMeters = Math.Max(0, lengthMeters);
        Status = string.IsNullOrWhiteSpace(status) ? "active" : status.Trim();
    }

    public Guid Id { get; }

    public string Label { get; }

    public string SourceDevice { get; }

    public string SourcePort { get; }

    public string TargetDevice { get; }

    public string TargetPort { get; }

    public string Medium { get; }

    public decimal LengthMeters { get; }

    public string Status { get; }
}
