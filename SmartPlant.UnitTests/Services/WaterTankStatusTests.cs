
using System;
using SmartPlantApi.Services;
using Xunit;

namespace SmartPlant.UnitTests.Services
{
    public class WaterTankStatusTests
    {
        private readonly DateTimeOffset _now =
            new DateTimeOffset(
                2026, 12, 6, 12, 0, 0,
                TimeSpan.Zero
            );

        // TEST 1 - Frisk status: tom beholder
        [Fact]
        public void FreshEmptyTank_ShouldReturnTrue()
        {
            var result =
                SystemStatusService.GetFreshWaterTankStatus(
                    true,
                    _now.AddSeconds(-10),
                    _now,
                    90
                );

            Assert.Equal(true, result);
        }

        // TEST 2 - Frisk status: vand i beholderen
        [Fact]
        public void FreshFullTank_ShouldReturnFalse()
        {
            var result =
                SystemStatusService.GetFreshWaterTankStatus(
                    false,
                    _now.AddSeconds(-10),
                    _now,
                    90
                );

            Assert.Equal(false, result);
        }

        // TEST 3 - Ingen status modtaget
        [Fact]
        public void MissingTankStatus_ShouldReturnNull()
        {
            var result =
                SystemStatusService.GetFreshWaterTankStatus(
                    null,
                    null,
                    _now,
                    90
                );

            Assert.Null(result);
        }

        // TEST 4 - Status er for gammel
        [Fact]
        public void OldTankStatus_ShouldReturnNull()
        {
            var result =
                SystemStatusService.GetFreshWaterTankStatus(
                    false,
                    _now.AddSeconds(-120),
                    _now,
                    90
                );

            Assert.Null(result);
        }

        // TEST 5 - Fremtidigt tidspunkt
        [Fact]
        public void FutureTankStatus_ShouldReturnNull()
        {
            var result =
                SystemStatusService.GetFreshWaterTankStatus(
                    true,
                    _now.AddSeconds(10),
                    _now,
                    90
                );

            Assert.Null(result);
        }

        // TEST 6 - Præcis på timeoutgrænsen
        [Fact]
        public void TankStatusAtTimeout_ShouldRemainValid()
        {
            var result =
                SystemStatusService.GetFreshWaterTankStatus(
                    true,
                    _now.AddSeconds(-90),
                    _now,
                    90
                );

            Assert.Equal(true, result);
        }

        // TEST 7 - Ugyldig timeout bruger standard
        [Fact]
        public void InvalidTimeout_ShouldUseDefault()
        {
            var result =
                SystemStatusService.GetFreshWaterTankStatus(
                    false,
                    _now.AddSeconds(-60),
                    _now,
                    0
                );

            Assert.Equal(false, result);
        }
    }
}
