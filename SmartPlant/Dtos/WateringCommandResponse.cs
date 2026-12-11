using SmartPlantApi.Models;

namespace SmartPlantApi.Dtos
{
    public class WateringCommandResponse
    {
        public int Id { get; set; }
        public int PlantId { get; set; }

        public int DurationSeconds { get; set; }
        public CommandStatus Status { get; set; }

        public DateTimeOffset RequestedAt { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
    }
}