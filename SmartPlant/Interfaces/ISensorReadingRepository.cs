using SmartPlantApi.Models;

namespace SmartPlantApi.Interfaces
{
    public interface ISensorReadingRepository
    {
        Task AddRangeAsync(
            IEnumerable<SensorReading> readings);

        Task<SensorReading?> GetByIdAsync(int id);

        Task<SensorReading?> GetLatestAsync(
            SensorType sensorType);

        Task<List<SensorReading>> GetHistoryAsync(
            SensorType sensorType,
            DateTimeOffset from,
            DateTimeOffset to);
    }
}