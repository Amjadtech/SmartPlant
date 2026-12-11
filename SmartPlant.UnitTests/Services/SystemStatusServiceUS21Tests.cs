
using System;
using SmartPlantApi.Services;
using Xunit;

namespace SmartPlant.UnitTests.Services
{
    public class SystemStatusServiceUS21Tests
    {
        private readonly DateTimeOffset _now =
            new DateTimeOffset(
                2026, 12, 6,
                12, 0, 0,
                TimeSpan.Zero
            );

        // TEST 1 - Frisk måling
        [Fact]
        public void FreshReading_ShouldReturnFalse()
        {
            var lastReading =
                _now.AddSeconds(-5);

            bool result =
                SystemStatusService.HasSensorConnectionTimedOut(
                    lastReading,
                    _now,
                    30
                );

            Assert.False(result);
        }

        // TEST 2 - For gammel måling
        [Fact]
        public void OldReading_ShouldReturnTrue()
        {
            var lastReading =
                _now.AddSeconds(-60);

            bool result =
                SystemStatusService.HasSensorConnectionTimedOut(
                    lastReading,
                    _now,
                    30
                );

            Assert.True(result);
        }

        // TEST 3 - Ingen måling i databasen
        [Fact]
        public void MissingReading_ShouldReturnTrue()
        {
            bool result =
                SystemStatusService.HasSensorConnectionTimedOut(
                    null,
                    _now,
                    30
                );

            Assert.True(result);
        }

        // TEST 4 - Ugyldigt fremtidigt tidsstempel
        [Fact]
        public void FutureReading_ShouldReturnTrue()
        {
            var lastReading =
                _now.AddSeconds(10);

            bool result =
                SystemStatusService.HasSensorConnectionTimedOut(
                    lastReading,
                    _now,
                    30
                );

            Assert.True(result);
        }

        // TEST 5 - Måling præcis på grænsen
        [Fact]
        public void ReadingExactlyAtTimeout_ShouldReturnFalse()
        {
            var lastReading =
                _now.AddSeconds(-30);

            bool result =
                SystemStatusService.HasSensorConnectionTimedOut(
                    lastReading,
                    _now,
                    30
                );

            Assert.False(result);
        }
    }
}
