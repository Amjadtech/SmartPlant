
using SmartPlantApi.Services;
using Xunit;

namespace SmartPlant.UnitTests
{
    public class US19LightSettingsTests
    {
        private readonly PlantSettingsService _service =
            new PlantSettingsService(null!, null!);

        [Theory]
        [InlineData("full sun", 1000, 2000)]
        [InlineData("FULL_SUN", 1000, 2000)]
        [InlineData("part sun", 600, 1200)]
        [InlineData("sun-part_shade", 600, 1200)]
        [InlineData("part shade", 350, 750)]
        [InlineData("full shade", 150, 350)]
        public void CalculateLightThresholds_ReturnsExpectedValues(
            string lightNeeds,
            double expectedMin,
            double expectedMax)
        {
            var (min, max) =
                _service.CalculateLightThresholds(lightNeeds);

            Assert.Equal(expectedMin, min);
            Assert.Equal(expectedMax, max);
        }

        [Theory]
        [InlineData("")]
        [InlineData("unknown")]
        public void CalculateLightThresholds_RejectsInvalidInput(
            string lightNeeds)
        {
            Assert.Throws<ArgumentException>(() =>
                _service.CalculateLightThresholds(lightNeeds));
        }
    }
}
