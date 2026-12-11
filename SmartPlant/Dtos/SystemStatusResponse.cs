namespace SmartPlantApi.Dtos
{
    public class SystemStatusResponse
    {
        public bool? IsSoilMoistureCritical { get; set; }
        public bool IsSensorConnectionLost { get; set; }
        public bool? IsPlantApiAvailable { get; set; }
        public bool? IsWaterTankEmpty { get; set; }

        public DateTimeOffset CheckedAt { get; set; }
    }
}