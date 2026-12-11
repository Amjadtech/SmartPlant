
using SmartPlant.UnitTests.Fakes;
using SmartPlantApi.Dtos;
using SmartPlantApi.Models;
using SmartPlantApi.Services;
using Xunit;

namespace SmartPlant.UnitTests.Services
{
    public class SensorReadingServiceTests
    {
        [Fact]
        public async Task SaveReadingsAsync_ShouldSaveValidReadings()
        {
            var repository = new FakeSensorReadingRepository();
            var service = new SensorReadingService(repository);

            var request = new SensorDataRequest
            {
                SoilMoisturePercent = 45,
                LightLevelLux = 650,
                RecordedAt = DateTimeOffset.UtcNow
            };

            await service.SaveReadingsAsync(request);

            Assert.Equal(2, repository.Readings.Count);
            Assert.Contains(repository.Readings,
                r => r.SensorType == SensorType.SoilMoisture &&
                     r.Value == 45);
            Assert.Contains(repository.Readings,
                r => r.SensorType == SensorType.Light &&
                     r.Value == 650);
        }

        [Fact]
        public async Task SaveReadingsAsync_ShouldRejectMissingReadings()
        {
            var repository = new FakeSensorReadingRepository();
            var service = new SensorReadingService(repository);

            var request = new SensorDataRequest
            {
                RecordedAt = DateTimeOffset.UtcNow
            };

            await Assert.ThrowsAsync<ArgumentException>(
                () => service.SaveReadingsAsync(request));

            Assert.Empty(repository.Readings);
        }

        [Fact]
        public async Task SaveReadingsAsync_ShouldRejectInvalidMoisture()
        {
            var repository = new FakeSensorReadingRepository();
            var service = new SensorReadingService(repository);

            var request = new SensorDataRequest
            {
                SoilMoisturePercent = 120,
                LightLevelLux = 650,
                RecordedAt = DateTimeOffset.UtcNow
            };

            await Assert.ThrowsAsync<ArgumentException>(
                () => service.SaveReadingsAsync(request));

            Assert.Empty(repository.Readings);
        }

        [Fact]
        public async Task SaveReadingsAsync_ShouldRejectInvalidLight()
        {
            var repository = new FakeSensorReadingRepository();
            var service = new SensorReadingService(repository);

            var request = new SensorDataRequest
            {
                SoilMoisturePercent = 40,
                LightLevelLux = -1,
                RecordedAt = DateTimeOffset.UtcNow
            };

            await Assert.ThrowsAsync<ArgumentException>(
                () => service.SaveReadingsAsync(request));

            Assert.Empty(repository.Readings);
        }

        [Fact]
        public async Task SaveReadingsAsync_ShouldAllowOnlyLight()
        {
            var repository = new FakeSensorReadingRepository();
            var service = new SensorReadingService(repository);

            var request = new SensorDataRequest
            {
                LightLevelLux = 500,
                RecordedAt = DateTimeOffset.UtcNow
            };

            await service.SaveReadingsAsync(request);

            var reading = Assert.Single(repository.Readings);
            Assert.Equal(SensorType.Light, reading.SensorType);
            Assert.Equal(500, reading.Value);
        }

        [Fact(Skip = "Afventer US04 og US07")]
        public void GetLatestReadingsAsync_ShouldReturnLatestReadings()
        {
            throw new NotImplementedException();
        }

        [Fact(Skip = "Afventer US04, US13 og US14")]
        public void GetHistoryAsync_ShouldReturnHistoricalReadings()
        {
            throw new NotImplementedException();
        }
    }
}
