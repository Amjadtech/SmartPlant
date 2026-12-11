using SmartPlantApi.Models;

namespace SmartPlantApi.Interfaces
{
    public interface IDeviceStatusRepository
    {
        Task<DeviceStatus?> GetLatestAsync();

        Task<DeviceStatus> SaveAsync(
            DeviceStatus status);
    }
}