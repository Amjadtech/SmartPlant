namespace SmartPlantApi.Dtos
{
    public class PlantSettingsResponse
    {
        public int PlantId { get; set; }

        public double MinSoilMoisturePercent { get; set; }
        public double MinLightLevelLux { get; set; }
        public double MaxLightLevelLux { get; set; }

        public int WateringDurationSeconds { get; set; }
        public int WateringCooldownMinutes { get; set; }

        public bool IsAutomaticWateringEnabled { get; set; }
        public bool IsAutomaticLightEnabled { get; set; }
    }
}