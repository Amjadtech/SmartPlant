
using Microsoft.EntityFrameworkCore;
using SmartPlantApi.Data;
using SmartPlantApi.Models;
using SmartPlantApi.Repositories;
using SmartPlantApi.Services;
using Xunit;

namespace SmartPlant.UnitTests.Services
{
    public class US12SettingsTests
    {
        [Theory]
        [InlineData("Frequent", 55)]
        [InlineData("Average", 40)]
        [InlineData("Minimum", 25)]
        [InlineData("None", 0)]
        public void CalculateMoistureThreshold_ReturnsExpectedValue(
            string wateringNeeds,
            double expected)
        {
            var options =
                new DbContextOptionsBuilder<SmartPlantDbContext>()
                .UseSqlServer(
                    @"Server=(localdb)\MSSQLLocalDB;" +
                    "Database=SmartPlant;" +
                    "Trusted_Connection=True;")
                .Options;

            using var context = new SmartPlantDbContext(options);

            var service = new PlantSettingsService(
                new PlantRepository(context),
                new PlantSettingsRepository(context));

            var result =
                service.CalculateMoistureThreshold(wateringNeeds);

            Assert.Equal(expected, result);
        }

        [Fact]
        public async Task GetActiveSettings_CreatesAndSavesThreshold()
        {
            var databaseName =
                $"SmartPlant_US12_Test_{Guid.NewGuid():N}";

            var options =
                new DbContextOptionsBuilder<SmartPlantDbContext>()
                .UseSqlServer(
                    $@"Server=(localdb)\MSSQLLocalDB;" +
                    $"Database={databaseName};" +
                    "Trusted_Connection=True;" +
                    "TrustServerCertificate=True;")
                .Options;

            await using var context =
                new SmartPlantDbContext(options);

            try
            {
                await context.Database.EnsureCreatedAsync();

                var plant = new Plant
                {
                    ExternalPlantId = "US12-TEST",
                    Name = "Testplante",
                    WateringNeeds = "Frequent",
                    LightNeeds = "full sun",
                    IsActive = true,
                    CreatedAt = DateTimeOffset.UtcNow
                };

                context.Plants.Add(plant);
                await context.SaveChangesAsync();

                var service = new PlantSettingsService(
                    new PlantRepository(context),
                    new PlantSettingsRepository(context));

                var result =
                    await service.GetActiveSettingsAsync();

                Assert.NotNull(result);
                Assert.Equal(plant.Id, result.PlantId);
                Assert.Equal(55, result.MinSoilMoisturePercent);
                Assert.True(result.IsAutomaticWateringEnabled);

                var saved = await context.PlantSettings
                    .AsNoTracking()
                    .SingleAsync();

                Assert.Equal(plant.Id, saved.PlantId);
                Assert.Equal(55, saved.MinSoilMoisturePercent);
            }
            finally
            {
                await context.Database.EnsureDeletedAsync();
            }
        }
    }
}
