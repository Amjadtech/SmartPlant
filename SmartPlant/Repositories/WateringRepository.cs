using Microsoft.EntityFrameworkCore;
using SmartPlantApi.Data;
using SmartPlantApi.Interfaces;
using SmartPlantApi.Models;

namespace SmartPlantApi.Repositories
{
    public class WateringRepository : IWateringRepository
    {
        private readonly SmartPlantDbContext _context;

        public WateringRepository(SmartPlantDbContext context)
        {
            _context = context;
        }

        public async Task<WateringEvent> AddAsync(
            WateringEvent wateringEvent)
        {
            ArgumentNullException.ThrowIfNull(wateringEvent);

            wateringEvent.Validate();

            _context.WateringEvents.Add(wateringEvent);
            await _context.SaveChangesAsync();

            return wateringEvent;
        }

        public async Task<List<WateringEvent>> GetHistoryAsync(int plantId)
        {
            if (plantId <= 0)
                throw new ArgumentException("Ugyldigt plante-ID.");

            return await _context.WateringEvents
                .AsNoTracking()
                .Where(w => w.PlantId == plantId)
                .OrderByDescending(w => w.WateredAt)
                .ThenByDescending(w => w.Id)
                .ToListAsync();
        }

        public Task<WateringEvent?> GetLatestAsync(
            int plantId)
        {
            throw new NotImplementedException();
        }

        public async Task<WateringEvent?> GetByCommandIdAsync(int commandId)
        {
            return await _context.WateringEvents
                .AsNoTracking()
                .FirstOrDefaultAsync(
                    w => w.CommandId == commandId);
        }
    }
}