namespace SmartPlantApi.Dtos
{
    public class LightStatusResponse
    {
        public double? LightLevelLux { get; set; }
        public string? LightLevelStatus { get; set; }
        public bool? IsGrowLightOn { get; set; }
        public DateTimeOffset? RecordedAt { get; set; }
    }
}