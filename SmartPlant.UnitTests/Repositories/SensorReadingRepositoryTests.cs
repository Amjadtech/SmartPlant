
using Microsoft.EntityFrameworkCore;
using SmartPlantApi.Data;
using SmartPlantApi.Models;
using SmartPlantApi.Repositories;
using Xunit;

namespace SmartPlant.UnitTests.Repositories
{
    public class SensorReadingRepositoryTests
    {
        private static async Task WithTestDatabaseAsync(
            Func<SmartPlantDbContext, Task> test)
        {
            var databaseName =
                $"SmartPlant_US04_Test_{Guid.NewGuid():N}";

            var connectionString =
                $@"Server=(localdb)\MSSQLLocalDB;
Database={databaseName};
Trusted_Connection=True;
TrustServerCertificate=True;";

            var options =
                new DbContextOptionsBuilder<SmartPlantDbContext>()
                    .UseSqlServer(connectionString)
                    .Options;

            await using var context =
                new SmartPlantDbContext(options);

            try
            {
                await context.Database.EnsureCreatedAsync();
                await test(context);
            }
            finally
            {
                await context.Database.EnsureDeletedAsync();
            }
        }

        private static SensorReading CreateReading(
            SensorType type,
            double value,
            DateTimeOffset recordedAt)
        {
            return new SensorReading
            {
                SensorType = type,
                Value = value,
                RecordedAt = recordedAt
            };
        }

        [Fact]
        public async Task AddRangeAsync_ShouldSaveSensorReadings()
        {
            await WithTestDatabaseAsync(async context =>
            {
                var repository =
                    new SensorReadingRepository(context);

                var now = DateTimeOffset.UtcNow;

                var readings = new[]
                {
                    CreateReading(
                        SensorType.SoilMoisture, 45, now),
                    CreateReading(
                        SensorType.Light, 650, now)
                };

                await repository.AddRangeAsync(readings);

                context.ChangeTracker.Clear();

                var saved = await context.SensorReadings
                    .AsNoTracking()
                    .ToListAsync();

                Assert.Equal(2, saved.Count);

                Assert.Contains(saved, r =>
                    r.SensorType == SensorType.SoilMoisture &&
                    r.Value == 45);

                Assert.Contains(saved, r =>
                    r.SensorType == SensorType.Light &&
                    r.Value == 650);
            });
        }

        [Fact]
        public async Task GetByIdAsync_ShouldReturnExistingReading()
        {
            await WithTestDatabaseAsync(async context =>
            {
                var repository =
                    new SensorReadingRepository(context);

                var reading = CreateReading(
                    SensorType.Light,
                    700,
                    DateTimeOffset.UtcNow);

                await repository.AddRangeAsync(
                    new[] { reading });

                var result = await repository.GetByIdAsync(
                    reading.Id);

                Assert.NotNull(result);
                Assert.Equal(700, result.Value);
                Assert.Equal(SensorType.Light, result.SensorType);
            });
        }

        [Fact]
        public async Task GetByIdAsync_ShouldReturnNull_WhenNotFound()
        {
            await WithTestDatabaseAsync(async context =>
            {
                var repository =
                    new SensorReadingRepository(context);

                var result =
                    await repository.GetByIdAsync(-1);

                Assert.Null(result);
            });
        }

        [Fact]
        public async Task GetLatestAsync_ShouldReturnLatestReading()
        {
            await WithTestDatabaseAsync(async context =>
            {
                var repository =
                    new SensorReadingRepository(context);

                var now = DateTimeOffset.UtcNow;

                await repository.AddRangeAsync(new[]
                {
                    CreateReading(
                        SensorType.Light, 300, now.AddHours(-2)),
                    CreateReading(
                        SensorType.Light, 800, now),
                    CreateReading(
                        SensorType.SoilMoisture, 40, now)
                });

                var result = await repository.GetLatestAsync(
                    SensorType.Light);

                Assert.NotNull(result);
                Assert.Equal(800, result.Value);
            });
        }

        [Fact]
        public async Task GetHistoryAsync_ShouldFilterBySensorType()
        {
            await WithTestDatabaseAsync(async context =>
            {
                var repository =
                    new SensorReadingRepository(context);

                var now = DateTimeOffset.UtcNow;

                await repository.AddRangeAsync(new[]
                {
                    CreateReading(
                        SensorType.Light, 400, now),
                    CreateReading(
                        SensorType.Light, 600, now),
                    CreateReading(
                        SensorType.SoilMoisture, 50, now)
                });

                var results = await repository.GetHistoryAsync(
                    SensorType.Light,
                    now.AddDays(-1),
                    now.AddDays(1));

                Assert.Equal(2, results.Count);

                Assert.All(results, reading =>
                    Assert.Equal(
                        SensorType.Light,
                        reading.SensorType));
            });
        }

        [Fact]
        public async Task GetHistoryAsync_ShouldFilterByDateRange()
        {
            await WithTestDatabaseAsync(async context =>
            {
                var repository =
                    new SensorReadingRepository(context);

                var now = DateTimeOffset.UtcNow;

                await repository.AddRangeAsync(new[]
                {
                    CreateReading(
                        SensorType.Light, 100, now.AddDays(-5)),
                    CreateReading(
                        SensorType.Light, 500, now.AddDays(-1)),
                    CreateReading(
                        SensorType.Light, 700, now)
                });

                var results = await repository.GetHistoryAsync(
                    SensorType.Light,
                    now.AddDays(-2),
                    now);

                Assert.Equal(2, results.Count);
                Assert.Equal(500, results[0].Value);
                Assert.Equal(700, results[1].Value);
            });
        }

        [Fact]
        public async Task AddRangeAsync_ShouldRejectInvalidReadings()
        {
            await WithTestDatabaseAsync(async context =>
            {
                var repository =
                    new SensorReadingRepository(context);

                var invalid = CreateReading(
                    SensorType.SoilMoisture,
                    150,
                    DateTimeOffset.UtcNow);

                await Assert.ThrowsAsync<
                    ArgumentOutOfRangeException>(
                    () => repository.AddRangeAsync(
                        new[] { invalid }));

                var count =
                    await context.SensorReadings.CountAsync();

                Assert.Equal(0, count);
            });
        }
    }
}
