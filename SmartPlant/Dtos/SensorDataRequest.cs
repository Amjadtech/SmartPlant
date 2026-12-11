namespace SmartPlantApi.Dtos
{
    public class SensorDataRequest
    {
        public double? SoilMoisturePercent { get; set; }
        public double? LightLevelLux { get; set; }
        public DateTimeOffset RecordedAt { get; set; }
    }
}