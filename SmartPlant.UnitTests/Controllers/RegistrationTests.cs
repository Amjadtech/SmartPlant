
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartPlantApi.Controllers;
using SmartPlantApi.Data;
using SmartPlantApi.Dtos;
using SmartPlantApi.Interfaces;
using SmartPlantApi.Models;
using SmartPlantApi.Repositories;
using SmartPlantApi.Services;
using Xunit;

namespace SmartPlant.UnitTests.Controllers
{
    public class US06RegistrationTests
    {
        private static SmartPlantDbContext CreateContext()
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

            return new SmartPlantDbContext(options);
        }

        private static WateringController CreateController(
            SmartPlantDbContext context,
            Plant? activePlant)
        {
            var service = new WateringService(
                new WateringRepository(context),
                new WateringCommandRepository(context),
                new FakeActivePlantRepository(activePlant),
                new PlantSettingsRepository(context),
                new DeviceStatusRepository(context)
            );

            return new WateringController(service);
        }

        private static WateringEventRequest CreateRequest(
            int plantId)
        {
            return new WateringEventRequest
            {
                PlantId = plantId,
                DurationSeconds = 2,
                WateredAt = DateTimeOffset.UtcNow,
                WateringType = WateringType.Automatic
            };
        }

        [Fact]
        public async Task RegisterWatering_ShouldReturn201_AndSaveInDatabase()
        {
            await using var context = CreateContext();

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

                var controller = CreateController(context, plant);
                var request = CreateRequest(plant.Id);

                var response =
                    await controller.RegisterWateringAsync(request);

                var result =
                    Assert.IsType<ObjectResult>(response.Result);

                Assert.Equal(201, result.StatusCode);

                var body =
                    Assert.IsType<WateringEventResponse>(result.Value);

                Assert.Equal(plant.Id, body.PlantId);
                Assert.Equal(2, body.DurationSeconds);
                Assert.Equal(WateringType.Automatic, body.WateringType);

                var saved = await context.WateringEvents
                    .AsNoTracking()
                    .SingleAsync();

                Assert.Equal(plant.Id, saved.PlantId);
                Assert.Equal(2, saved.DurationSeconds);
                Assert.Equal(request.WateredAt, saved.WateredAt);
                Assert.Equal(WateringType.Automatic, saved.WateringType);
            }
            finally
            {
                await context.Database.EnsureDeletedAsync();
            }
        }

        [Fact]
        public async Task RegisterWatering_ShouldReturn409_WithoutActivePlant()
        {
            await using var context = CreateContext();

            var controller = CreateController(context, null);

            var response = await controller.RegisterWateringAsync(
                CreateRequest(1)
            );

            var result =
                Assert.IsType<ConflictObjectResult>(response.Result);

            Assert.Equal(409, result.StatusCode);
        }

        [Fact]
        public async Task RegisterWatering_ShouldReturn400_ForWrongPlant()
        {
            await using var context = CreateContext();

            var activePlant = new Plant
            {
                Id = 1,
                Name = "Aktiv plante",
                IsActive = true
            };

            var controller = CreateController(
                context,
                activePlant
            );

            var response = await controller.RegisterWateringAsync(
                CreateRequest(2)
            );

            var result =
                Assert.IsType<BadRequestObjectResult>(response.Result);

            Assert.Equal(400, result.StatusCode);
        }

        private class FakeActivePlantRepository : IPlantRepository
        {
            private readonly Plant? _activePlant;

            public FakeActivePlantRepository(Plant? activePlant)
            {
                _activePlant = activePlant;
            }

            public Task<Plant?> GetActivePlantAsync()
            {
                return Task.FromResult(_activePlant);
            }

            public Task<List<Plant>> GetAllAsync()
            {
                throw new NotImplementedException();
            }

            public Task<Plant?> GetByIdAsync(int id)
            {
                throw new NotImplementedException();
            }

            public Task<Plant> AddAsync(Plant plant)
            {
                throw new NotImplementedException();
            }

            public Task UpdateAsync(Plant plant)
            {
                throw new NotImplementedException();
            }

            public Task SetActivePlantAsync(int plantId)
            {
                throw new NotImplementedException();
            }
        }
    }
}
