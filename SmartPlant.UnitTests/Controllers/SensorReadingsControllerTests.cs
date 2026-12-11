
using Microsoft.AspNetCore.Mvc;
using SmartPlant.UnitTests.Fakes;
using SmartPlantApi.Controllers;
using SmartPlantApi.Dtos;
using SmartPlantApi.Services;
using Xunit;

namespace SmartPlant.UnitTests.Controllers
{
    public class SensorReadingsControllerTests
    {
        [Fact]
        public async Task CreateAsync_ShouldReturn201_WhenReadingsAreValid()
        {
            var repository = new FakeSensorReadingRepository();
            var service = new SensorReadingService(repository);
            var controller = new SensorReadingsController(service);

            var request = new SensorDataRequest
            {
                SoilMoisturePercent = 45,
                LightLevelLux = 650,
                RecordedAt = DateTimeOffset.UtcNow
            };

            var result = await controller.CreateAsync(request);

            var response = Assert.IsType<StatusCodeResult>(result);

            Assert.Equal(201, response.StatusCode);
            Assert.Equal(2, repository.Readings.Count);
        }

        [Fact]
        public async Task CreateAsync_ShouldReturn400_WhenReadingsAreInvalid()
        {
            var repository = new FakeSensorReadingRepository();
            var service = new SensorReadingService(repository);
            var controller = new SensorReadingsController(service);

            var request = new SensorDataRequest
            {
                SoilMoisturePercent = -10,
                LightLevelLux = 650,
                RecordedAt = DateTimeOffset.UtcNow
            };

            var result = await controller.CreateAsync(request);

            Assert.IsType<BadRequestObjectResult>(result);
            Assert.Empty(repository.Readings);
        }

        [Fact(Skip = "Afventer US04 og US07")]
        public void GetLatestAsync_ShouldReturn200()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Afventer US04, US13 og US14")]
        public void GetHistoryAsync_ShouldReturn200()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Afventer historikimplementering")]
        public void GetHistoryAsync_ShouldReturn400_WhenDateRangeIsInvalid()
        {
            throw new NotImplementedException();
        }


        [Fact]
        public async Task CreateAsync_ShouldReturn503_WhenDatabaseFails()
        {
            // Arrange
            var repository = new FakeSensorReadingRepository
            {
                SimulateDatabaseFailure = true
            };

            var service = new SensorReadingService(repository);
            var controller = new SensorReadingsController(service);

            var request = new SensorDataRequest
            {
                SoilMoisturePercent = 45,
                LightLevelLux = 650,
                RecordedAt = DateTimeOffset.UtcNow
            };

            // Act
            var response = await controller.CreateAsync(request);

            // Assert
            var result = Assert.IsType<ObjectResult>(response);
            Assert.Equal(503, result.StatusCode);
        }

    }
}
