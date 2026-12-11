
using Microsoft.EntityFrameworkCore;
using SmartPlantApi.Data;
using SmartPlantApi.Interfaces;
using SmartPlantApi.Models;

namespace SmartPlantApi.Repositories
{
    public class PlantRepository : IPlantRepository
    {
        private readonly SmartPlantDbContext _context;

        public PlantRepository(SmartPlantDbContext context)
        {
            _context = context;
        }

        // US10 – Hent alle gemte planter
        public async Task<List<Plant>> GetAllAsync()
        {
            return await _context.Plants
                .AsNoTracking()
                .OrderByDescending(p => p.Id)
                .ToListAsync();
        }

        // US10 – Hent plante efter ID
        public async Task<Plant?> GetByIdAsync(int id)
        {
            return await _context.Plants
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        // US10 – Gem plante i SQL
        public async Task<Plant> AddAsync(Plant plant)
        {
            ArgumentNullException.ThrowIfNull(plant);

            plant.Validate();

            await _context.Plants.AddAsync(plant);
            await _context.SaveChangesAsync();

            return plant;
        }

        // US11
        public Task UpdateAsync(Plant plant)
        {
            throw new NotImplementedException();
        }

        public async Task<Plant?> GetActivePlantAsync()
        {
            return await _context.Plants
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.IsActive);
        }

        public async Task SetActivePlantAsync(int plantId)
        {
            if (plantId <= 0)
                throw new ArgumentException("Ugyldigt plante-ID.");

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var plant = await _context.Plants
                .FirstOrDefaultAsync(p => p.Id == plantId);

            if (plant == null)
                throw new KeyNotFoundException("Planten blev ikke fundet.");

            await _context.Plants
                .Where(p => p.IsActive && p.Id != plantId)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(p => p.IsActive, false));

            plant.IsActive = true;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
    }
}
