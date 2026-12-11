
using Microsoft.EntityFrameworkCore;
using SmartPlantApi.Data;
using SmartPlantApi.Models;
using SmartPlantApi.Repositories;
using Xunit;

namespace SmartPlant.UnitTests.Repositories
{
    public class PlantRepositoryUS11Tests
    {
        private static SmartPlantDbContext CreateContext()
        {
            var databaseName =
                $"SmartPlant_US11_Test_{Guid.NewGuid():N}";

            var options =
                new DbContextOptionsBuilder<SmartPlantDbContext>()
                .UseSqlServer(
                    $@"Server=(localdb)\MSSQLLocalDB;" +
                    $"Database={databaseName};" +
                    "Trusted_Connection=True;" +
                    "TrustServerCertificate=True;")
                .Options;

            return new SmartPlantDbContext(options);
        }

        private static Plant CreatePlant(
            string externalId,
            string name,
            bool isActive = false)
        {
            return new Plant
            {
                ExternalPlantId = externalId,
                Name = name,
                WateringNeeds = "Average",
                LightNeeds = "full sun",
                IsActive = isActive,
                CreatedAt = DateTimeOffset.UtcNow
            };
        }

        [Fact]
        public async Task SetActivePlant_ShouldAllowOnlyOneActivePlant()
        {
            await using var context = CreateContext();

            try
            {
                await context.Database.EnsureCreatedAsync();

                var first = CreatePlant("1", "Plante 1", true);
                var second = CreatePlant("2", "Plante 2");

                context.Plants.AddRange(first, second);
                await context.SaveChangesAsync();

                var repository = new PlantRepository(context);

                await repository.SetActivePlantAsync(second.Id);

                var plants = await context.Plants
                    .AsNoTracking()
                    .ToListAsync();

                Assert.Single(plants.Where(p => p.IsActive));
                Assert.True(
                    plants.Single(p => p.Id == second.Id).IsActive
                );
                Assert.False(
                    plants.Single(p => p.Id == first.Id).IsActive
                );
            }
            finally
            {
                await context.Database.EnsureDeletedAsync();
            }
        }

        [Fact]
        public async Task SetActivePlant_ShouldRejectUnknownPlant()
        {
            await using var context = CreateContext();

            try
            {
                await context.Database.EnsureCreatedAsync();

                var plant = CreatePlant("1", "Plante 1", true);
                context.Plants.Add(plant);
                await context.SaveChangesAsync();

                var repository = new PlantRepository(context);

                await Assert.ThrowsAsync<KeyNotFoundException>(
                    () => repository.SetActivePlantAsync(999)
                );

                var active = await repository.GetActivePlantAsync();

                Assert.NotNull(active);
                Assert.Equal(plant.Id, active.Id);
            }
            finally
            {
                await context.Database.EnsureDeletedAsync();
            }
        }
    }
}
