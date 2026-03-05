namespace IpaMonitoring.Modules.Ipam.Contracts.Responses;

public sealed record DevicePowerFeedResponse(
    Guid Id,
    Guid DeviceId,
    string DeviceName,
    string FeedName,
    string Source,
    int Voltage,
    int PowerWatts,
    bool IsRedundant);
