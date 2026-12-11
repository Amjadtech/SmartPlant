using SmartPlantApi.Models;

namespace SmartPlantApi.Dtos
{
    public class WateringEventResponse
    {
        public int Id { get; set; }
        public int PlantId { get; set; }

        public DateTimeOffset WateredAt { get; set; }
        public int DurationSeconds { get; set; }

        public WateringType WateringType { get; set; }
    }
}