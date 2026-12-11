namespace SmartPlantApi.Dtos
{
    public class DeviceStatusResponse
    {
        public bool IsWaterTankEmpty { get; set; }
        public bool IsPumpRunning { get; set; }
        public bool IsGrowLightOn { get; set; }

        public bool IsSoilSensorConnected { get; set; }
        public bool IsLightSensorConnected { get; set; }

        public DateTimeOffset UpdatedAt { get; set; }
    }
}