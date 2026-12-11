using SmartPlantApi.Models;

namespace SmartPlantApi.Dtos
{
    public class SensorHistoryResponse
    {
        public SensorType SensorType { get; set; }
        public double Value { get; set; }
        public DateTimeOffset RecordedAt { get; set; }
    }
}