namespace SmartPlantApi.Models
{
    public class WateringCommand
    {
        public int Id { get; set; }
        public int PlantId { get; set; }

        public DateTimeOffset RequestedAt { get; set; }
        public int DurationSeconds { get; set; }

        public CommandStatus Status { get; set; }
            = CommandStatus.Pending;

        public DateTimeOffset? CompletedAt { get; set; }

        public Plant Plant { get; set; } = null!;
    }
}