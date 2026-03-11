namespace IpaMonitoring.Modules.Ipam.Contracts.Requests;

public sealed record CreateRackDeviceRequest(string Name, string Category, int UnitStart, int UnitSize = 1);
