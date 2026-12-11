using SmartPlantApi.Models;

namespace SmartPlantApi.Models
{
    public class WateringEvent
    {
        public int Id { get; set; }
        public int PlantId { get; set; }

        public DateTimeOffset WateredAt { get; set; }
        public int DurationSeconds { get; set; }
        public WateringType WateringType { get; set; }

        public int? CommandId { get; set; }

        public Plant Plant { get; set; } = null!;
        public WateringCommand? Command { get; set; }

        public void Validate()
        {
            if (PlantId <= 0)
                throw new ArgumentException("PlantId skal være større end 0.");

            if (WateredAt == default)
                throw new ArgumentException("Vandingstidspunkt mangler.");

            if (DurationSeconds <= 0)
                throw new ArgumentException("Vandingsvarigheden skal være positiv.");

            if (!Enum.IsDefined(typeof(WateringType), WateringType))
                throw new ArgumentException("Ugyldig vandingstype.");
        }
    }
}