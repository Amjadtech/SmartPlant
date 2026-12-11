
using SmartPlantApi.Models;
using Xunit;

namespace SmartPlant.UnitTests.Models
{
    public class SensorReadingTests
    {
        [Fact]
        public void Validate_ShouldAcceptValidSensorReading()
        {
            var reading = new SensorReading
            {
                SensorType = SensorType.SoilMoisture,
                Value = 45,
                RecordedAt = DateTimeOffset.UtcNow
            };

            reading.Validate();
        }

        [Fact]
        public void Validate_ShouldRejectNegativeValue()
        {
            var reading = new SensorReading
            {
                SensorType = SensorType.Light,
                Value = -10,
                RecordedAt = DateTimeOffset.UtcNow
            };

            Assert.Throws<ArgumentOutOfRangeException>(
                () => reading.Validate());
        }

        [Fact]
        public void Validate_ShouldRejectMoistureAbove100()
        {
            var reading = new SensorReading
            {
                SensorType = SensorType.SoilMoisture,
                Value = 120,
                RecordedAt = DateTimeOffset.UtcNow
            };

            Assert.Throws<ArgumentOutOfRangeException>(
                () => reading.Validate());
        }

        [Theory]
        [InlineData(double.NaN)]
        [InlineData(double.PositiveInfinity)]
        [InlineData(double.NegativeInfinity)]
        public void Validate_ShouldRejectNonFiniteValues(
            double value)
        {
            var reading = new SensorReading
            {
                SensorType = SensorType.Light,
                Value = value,
                RecordedAt = DateTimeOffset.UtcNow
            };

            Assert.Throws<ArgumentOutOfRangeException>(
                () => reading.Validate());
        }

        [Fact]
        public void Validate_ShouldRejectMissingTimestamp()
        {
            var reading = new SensorReading
            {
                SensorType = SensorType.Light,
                Value = 600
            };

            Assert.Throws<ArgumentException>(
                () => reading.Validate());
        }
    }
}
