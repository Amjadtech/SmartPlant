
using Microsoft.EntityFrameworkCore;
using SmartPlantApi.Data;
using SmartPlantApi.Interfaces;
using SmartPlantApi.Models;

namespace SmartPlantApi.Repositories
{
    public class WateringCommandRepository
        : IWateringCommandRepository
    {
        private readonly SmartPlantDbContext _context;

        public WateringCommandRepository(
            SmartPlantDbContext context)
        {
            _context = context;
        }

        public async Task<WateringCommand> AddAsync(
            WateringCommand command)
        {
            ArgumentNullException.ThrowIfNull(command);

            if (command.PlantId <= 0 ||
                command.DurationSeconds < 1 ||
                command.DurationSeconds > 10)
            {
                throw new ArgumentException(
                    "Ugyldig vandingskommando.");
            }

            await _context.WateringCommands.AddAsync(command);
            await _context.SaveChangesAsync();

            return command;
        }

        public async Task<WateringCommand?> GetByIdAsync(int id)
        {
            return await _context.WateringCommands
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<List<WateringCommand>>
            GetPendingAsync()
        {
            return await _context.WateringCommands
                .AsNoTracking()
                .Where(c => c.Status == CommandStatus.Pending)
                .OrderBy(c => c.RequestedAt)
                .ThenBy(c => c.Id)
                .ToListAsync();
        }

        // Hent og reserver én kommando.
        // Status ændres atomisk, så samme kommando
        // ikke kan hentes af to processer samtidig.
        public async Task<WateringCommand?> ClaimNextAsync()
        {
            for (int attempt = 0; attempt < 5; attempt++)
            {
                var candidate = await _context.WateringCommands
                    .AsNoTracking()
                    .Where(c => c.Status == CommandStatus.Pending)
                    .OrderBy(c => c.RequestedAt)
                    .ThenBy(c => c.Id)
                    .Select(c => new { c.Id })
                    .FirstOrDefaultAsync();

                if (candidate == null)
                    return null;

                var updated = await _context.WateringCommands
                    .Where(c =>
                        c.Id == candidate.Id &&
                        c.Status == CommandStatus.Pending)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(
                            c => c.Status,
                            CommandStatus.Processing));

                if (updated == 1)
                {
                    return await _context.WateringCommands
                        .AsNoTracking()
                        .FirstAsync(c => c.Id == candidate.Id);
                }
            }

            throw new InvalidOperationException(
                "Kunne ikke reservere vandingskommandoen.");
        }

        public async Task UpdateAsync(WateringCommand command)
        {
            ArgumentNullException.ThrowIfNull(command);

            _context.WateringCommands.Update(command);
            await _context.SaveChangesAsync();
        }
    }
}
