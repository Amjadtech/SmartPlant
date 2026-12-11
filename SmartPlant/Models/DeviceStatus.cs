namespace SmartPlantApi.Models
{
    public class DeviceStatus
    {
        public int Id { get; set; }

        public bool IsWaterTankEmpty { get; set; }
        public bool IsPumpRunning { get; set; }
        public bool IsGrowLightOn { get; set; }

        public bool IsSoilSensorConnected { get; set; }
        public bool IsLightSensorConnected { get; set; }

        public DateTimeOffset UpdatedAt { get; set; }
    }
}