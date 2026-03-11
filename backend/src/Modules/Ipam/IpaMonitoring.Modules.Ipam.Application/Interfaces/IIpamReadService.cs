using System.Text.Json;
using IpaMonitoring.Modules.Ipam.Application.Dtos;

namespace IpaMonitoring.Modules.Ipam.Application.Interfaces;

public interface IIpamReadService
{
    Task<IpamSnapshotDto> GetSnapshotAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<ChangeJournalEntryDto>> GetChangeJournalAsync(string? userLogin, int take = 200, CancellationToken cancellationToken = default);
}
