
using Microsoft.EntityFrameworkCore;
using SmartPlantApi.Data;
using SmartPlantApi.Models;
using SmartPlantApi.Repositories;
using Xunit;

namespace SmartPlant.UnitTests.Repositories
{
    public class WateringRepositoryTests
    {
        [Fact]
        public async Task AddAsync_ShouldSaveWateringEventInDatabase()
        {
            var databaseName =
                $"SmartPlant_US06_Test_{Guid.NewGuid():N}";

            var options =
                new DbContextOptionsBuilder<SmartPlantDbContext>()
                    .UseSqlServer(
                        $@"Server=(localdb)\MSSQLLocalDB;" +
                        $"Database={databaseName};" +
                        "Trusted_Connection=True;" +
                        "TrustServerCertificate=True;")
                    .Options;

            await using var context = new SmartPlantDbContext(options);

            try
            {
                await context.Database.EnsureCreatedAsync();

                var plant = new Plant
                {
                    ExternalPlantId = "US06-TEST",
                    Name = "Testplante",
                    WateringNeeds = "Medium",
                    LightNeeds = "Medium",
                    IsActive = true,
                    CreatedAt = DateTimeOffset.UtcNow
                };

                context.Plants.Add(plant);
                await context.SaveChangesAsync();

                var repository = new WateringRepository(context);

                var wateringEvent = new WateringEvent
                {
                    PlantId = plant.Id,
                    WateredAt = DateTimeOffset.UtcNow,
                    DurationSeconds = 2,
                    WateringType = WateringType.Automatic
                };

                await repository.AddAsync(wateringEvent);

                var saved = await context.WateringEvents
                    .AsNoTracking()
                    .SingleAsync();

                Assert.True(saved.Id > 0);
                Assert.Equal(plant.Id, saved.PlantId);
                Assert.Equal(2, saved.DurationSeconds);
                Assert.Equal(
                    WateringType.Automatic,
                    saved.WateringType
                );
            }
            finally
            {
                await context.Database.EnsureDeletedAsync();
            }
        }
    }
}
