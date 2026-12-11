
using Microsoft.EntityFrameworkCore;
using SmartPlantApi.Data;
using SmartPlantApi.Interfaces;
using SmartPlantApi.Models;

namespace SmartPlantApi.Repositories
{
    public class PlantSettingsRepository : IPlantSettingsRepository
    {
        private readonly SmartPlantDbContext _context;

        public PlantSettingsRepository(SmartPlantDbContext context)
        {
            _context = context;
        }

        public async Task<PlantSettings?> GetByPlantIdAsync(
            int plantId)
        {
            return await _context.PlantSettings
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.PlantId == plantId);
        }

        public async Task<PlantSettings> AddAsync(
            PlantSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            settings.Validate();

            await _context.PlantSettings.AddAsync(settings);
            await _context.SaveChangesAsync();

            return settings;
        }

        public async Task UpdateAsync(PlantSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            settings.Validate();

            _context.PlantSettings.Update(settings);
            await _context.SaveChangesAsync();
        }
    }
}
