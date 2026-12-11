
using SmartPlantApi.Interfaces;
using SmartPlantApi.Models;

namespace SmartPlant.UnitTests.Fakes
{
    public class FakeSensorReadingRepository
        : ISensorReadingRepository
    {
        public List<SensorReading> Readings { get; } = new();
        public bool SimulateDatabaseFailure { get; set; }

        public Task AddRangeAsync(IEnumerable<SensorReading> readings)
        {
            if (SimulateDatabaseFailure)
            {
                throw new Microsoft.EntityFrameworkCore.DbUpdateException(
                    "Simuleret databasefejl.");
            }

            Readings.AddRange(readings);
            return Task.CompletedTask;
        }

        public Task<SensorReading?> GetByIdAsync(int id)
        {
            return Task.FromResult(
                Readings.FirstOrDefault(r => r.Id == id));
        }

        public Task<SensorReading?> GetLatestAsync(
            SensorType sensorType)
        {
            return Task.FromResult(
                Readings
                    .Where(r => r.SensorType == sensorType)
                    .OrderByDescending(r => r.RecordedAt)
                    .FirstOrDefault());
        }

        public Task<List<SensorReading>> GetHistoryAsync(
            SensorType sensorType,
            DateTimeOffset from,
            DateTimeOffset to)
        {
            return Task.FromResult(
                Readings
                    .Where(r =>
                        r.SensorType == sensorType &&
                        r.RecordedAt >= from &&
                        r.RecordedAt <= to)
                    .OrderBy(r => r.RecordedAt)
                    .ToList());
        }
    }
}
