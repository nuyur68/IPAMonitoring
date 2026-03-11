using System.Text.Json;

namespace IpaMonitoring.Modules.Ipam.Application.Interfaces;

public interface IIpamWriteService
{
    Task<int> BulkDeleteAsync(
        string resource,
        IReadOnlyCollection<Guid> ids,
        string actorLogin,
        string actorFullName,
        CancellationToken cancellationToken = default);

    Task<Guid?> QuickAddAsync(
        string resource,
        string actorLogin,
        string actorFullName,
        CancellationToken cancellationToken = default);

    Task<Guid?> CreateEntityAsync(
        string resource,
        JsonElement data,
        string actorLogin,
        string actorFullName,
        CancellationToken cancellationToken = default);

    Task<bool> UpdateEntityAsync(
        string resource,
        Guid id,
        JsonElement data,
        string actorLogin,
        string actorFullName,
        CancellationToken cancellationToken = default);

    Task<bool> AssignDeviceToRackAsync(
        Guid rackId,
        Guid deviceId,
        int unitStart,
        int unitSize,
        string actorLogin,
        string actorFullName,
        CancellationToken cancellationToken = default);

    Task<Guid?> CreateDeviceInRackAsync(
        Guid rackId,
        string name,
        string category,
        int unitStart,
        int unitSize,
        string actorLogin,
        string actorFullName,
        CancellationToken cancellationToken = default);
}
