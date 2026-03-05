using IpaMonitoring.BuildingBlocks.Application.Abstractions;

namespace IpaMonitoring.BuildingBlocks.Infrastructure.Time;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
