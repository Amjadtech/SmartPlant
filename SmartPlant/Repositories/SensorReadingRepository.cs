
using Microsoft.EntityFrameworkCore;
using SmartPlantApi.Data;
using SmartPlantApi.Interfaces;
using SmartPlantApi.Models;

namespace SmartPlantApi.Repositories
{
    public class SensorReadingRepository : ISensorReadingRepository
    {
        private readonly SmartPlantDbContext _context;

        public SensorReadingRepository(SmartPlantDbContext context)
        {
            _context = context;
        }

        public async Task AddRangeAsync(
            IEnumerable<SensorReading> readings)
        {
            ArgumentNullException.ThrowIfNull(readings);

            var readingList = readings.ToList();

            if (readingList.Count == 0)
            {
                throw new ArgumentException(
                    "Der skal være mindst én måling.",
                    nameof(readings));
            }

            foreach (var reading in readingList)
            {
                if (reading == null)
                {
                    throw new ArgumentException(
                        "En sensormåling må ikke være null.",
                        nameof(readings));
                }

                reading.Validate();
            }

            await _context.SensorReadings
                .AddRangeAsync(readingList);

            await _context.SaveChangesAsync();
        }

        public async Task<SensorReading?> GetByIdAsync(int id)
        {
            return await _context.SensorReadings
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        public async Task<SensorReading?> GetLatestAsync(
            SensorType sensorType)
        {
            return await _context.SensorReadings
                .AsNoTracking()
                .Where(r => r.SensorType == sensorType)
                .OrderByDescending(r => r.RecordedAt)
                .ThenByDescending(r => r.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<List<SensorReading>> GetHistoryAsync(
            SensorType sensorType,
            DateTimeOffset from,
            DateTimeOffset to)
        {
            if (from > to)
            {
                throw new ArgumentException(
                    "Startdato må ikke være efter slutdato.");
            }

            return await _context.SensorReadings
                .AsNoTracking()
                .Where(r =>
                    r.SensorType == sensorType &&
                    r.RecordedAt >= from &&
                    r.RecordedAt <= to)
                .OrderBy(r => r.RecordedAt)
                .ThenBy(r => r.Id)
                .ToListAsync();
        }
    }
}
