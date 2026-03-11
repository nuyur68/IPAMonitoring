using IpaMonitoring.Modules.LogAnalytics.Application.Dtos;

namespace IpaMonitoring.Modules.LogAnalytics.Application.Interfaces;

public interface IMonitoringSettingsService
{
    Task<IReadOnlyDictionary<Guid, MonitoringDeviceSettingDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<MonitoringDeviceSettingDto> GetByDeviceAsync(Guid deviceId, CancellationToken cancellationToken = default);
    Task<MonitoringDeviceSettingDto> UpsertAsync(
        Guid deviceId,
        MonitoringDeviceSettingUpsertDto payload,
        CancellationToken cancellationToken = default);
}
