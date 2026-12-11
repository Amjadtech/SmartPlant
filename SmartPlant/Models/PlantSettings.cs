namespace SmartPlantApi.Models
{
    public class PlantSettings
    {
        public int Id { get; set; }
        public int PlantId { get; set; }

        public double MinSoilMoisturePercent { get; set; }
        public double MinLightLevelLux { get; set; }
        public double MaxLightLevelLux { get; set; }

        public int WateringDurationSeconds { get; set; }
        public int WateringCooldownMinutes { get; set; }

        public bool IsAutomaticWateringEnabled { get; set; }
        public bool IsAutomaticLightEnabled { get; set; }
        public bool IsMoistureThresholdManuallySet { get; set; }

        public DateTimeOffset UpdatedAt { get; set; }

        public Plant Plant { get; set; } = null!;

        public void Validate()
        {
            if (PlantId <= 0)
                throw new ArgumentException("Ugyldigt plante-ID.");

            if (!double.IsFinite(MinSoilMoisturePercent) ||
                MinSoilMoisturePercent < 0 ||
                MinSoilMoisturePercent > 100)
                throw new ArgumentException("Ugyldig fugtighedsgrænse.");

            if (!double.IsFinite(MinLightLevelLux) ||
                !double.IsFinite(MaxLightLevelLux) ||
                MinLightLevelLux < 0 ||
                MaxLightLevelLux < 0)
                throw new ArgumentException("Ugyldige lysgrænser.");

            if (WateringDurationSeconds < 1 ||
                WateringDurationSeconds > 10)
                throw new ArgumentException("Ugyldig vandingsvarighed.");

            if (WateringCooldownMinutes < 1 ||
                WateringCooldownMinutes > 1440)
                throw new ArgumentException("Ugyldig cooldown.");

            if (UpdatedAt == default)
                throw new ArgumentException("Opdateringstidspunkt mangler.");
        }
    }
}