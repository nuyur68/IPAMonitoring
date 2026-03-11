namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record RackDeviceActionResponse(bool Success, Guid? DeviceId, string Message);
