using Microsoft.EntityFrameworkCore;
using SmartPlantApi.Data;
using SmartPlantApi.Interfaces;
using SmartPlantApi.Models;

namespace SmartPlantApi.Repositories
{
    public class DeviceStatusRepository
        : IDeviceStatusRepository
    {
        private readonly SmartPlantDbContext _context;

        public DeviceStatusRepository(
            SmartPlantDbContext context)
        {
            _context = context;
        }

        public async Task<DeviceStatus?> GetLatestAsync()
        {
            return await _context.DeviceStatuses
                .AsNoTracking()
                .OrderByDescending(s => s.UpdatedAt)
                .ThenByDescending(s => s.Id)
                .FirstOrDefaultAsync();
        }


        public async Task<DeviceStatus> SaveAsync(DeviceStatus status)
        {
            ArgumentNullException.ThrowIfNull(status);

            // Genbrug den seneste række i stedet for at oprette
            // tusindvis af statusrækker under længere drift.
            var latest = await _context.DeviceStatuses
                .OrderByDescending(d => d.UpdatedAt)
                .ThenByDescending(d => d.Id)
                .FirstOrDefaultAsync();

            if (latest == null)
            {
                await _context.DeviceStatuses.AddAsync(status);
                await _context.SaveChangesAsync();

                return status;
            }

            latest.IsWaterTankEmpty = status.IsWaterTankEmpty;
            latest.IsPumpRunning = status.IsPumpRunning;
            latest.IsGrowLightOn = status.IsGrowLightOn;
            latest.IsSoilSensorConnected =
                status.IsSoilSensorConnected;
            latest.IsLightSensorConnected =
                status.IsLightSensorConnected;
            latest.UpdatedAt = status.UpdatedAt;

            await _context.SaveChangesAsync();

            return latest;
        }

    }
}