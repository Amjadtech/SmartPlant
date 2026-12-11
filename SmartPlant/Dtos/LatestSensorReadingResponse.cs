namespace SmartPlantApi.Dtos
{
    public class LatestSensorReadingsResponse
    {
        public double? SoilMoisturePercent { get; set; }
        public DateTimeOffset? SoilMoistureRecordedAt { get; set; }

        public double? LightLevelLux { get; set; }
        public DateTimeOffset? LightLevelRecordedAt { get; set; }
    }
}