
namespace SmartPlantApi.Models
{
    public class SensorReading
    {
        public int Id { get; set; }
        public SensorType SensorType { get; set; }
        public double Value { get; set; }
        public DateTimeOffset RecordedAt { get; set; }

        public void Validate()
        {
            if (!Enum.IsDefined(typeof(SensorType), SensorType))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(SensorType),
                    "Ugyldig sensortype.");
            }

            if (!double.IsFinite(Value))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(Value),
                    "Målingen skal være et gyldigt tal.");
            }

            if (SensorType == SensorType.SoilMoisture &&
                (Value < 0 || Value > 100))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(Value),
                    "Jordfugtighed skal være mellem 0 og 100.");
            }

            if (SensorType == SensorType.Light && Value < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(Value),
                    "Lysniveau må ikke være negativt.");
            }

            if (RecordedAt == default)
            {
                throw new ArgumentException(
                    "Målingen skal have et gyldigt tidsstempel.",
                    nameof(RecordedAt));
            }
        }
    }
}
