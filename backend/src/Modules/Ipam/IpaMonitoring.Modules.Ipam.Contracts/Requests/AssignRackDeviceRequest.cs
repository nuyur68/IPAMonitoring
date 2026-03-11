namespace IpaMonitoring.Modules.Ipam.Contracts.Requests;

public sealed record AssignRackDeviceRequest(Guid DeviceId, int UnitStart, int UnitSize = 1);
