namespace IpaMonitoring.BuildingBlocks.Application.Abstractions;

public interface IDateTimeProvider
{
    DateTimeOffset UtcNow { get; }
}
