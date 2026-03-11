namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record QuickAddIpamResponse(string Resource, Guid? CreatedId);
