
using SmartPlantApi.Dtos;
using SmartPlantApi.Interfaces;
using SmartPlantApi.Models;

namespace SmartPlantApi.Services
{
    public class DeviceStatusService
    {
        private readonly IDeviceStatusRepository _repository;
        private readonly IConfiguration _configuration;

        public DeviceStatusService(
            IDeviceStatusRepository repository,
            IConfiguration configuration)
        {
            _repository = repository;
            _configuration = configuration;
        }

        // US18 – Modtag status fra Python
        public async Task<DeviceStatusResponse> UpdateStatusAsync(
            DeviceStatusRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            var deviceStatus = new DeviceStatus
            {
                IsWaterTankEmpty = request.IsWaterTankEmpty,
                IsPumpRunning = request.IsPumpRunning,
                IsGrowLightOn = request.IsGrowLightOn,

                IsSoilSensorConnected =
                    request.IsSoilSensorConnected,

                IsLightSensorConnected =
                    request.IsLightSensorConnected,

                // Serverens modtagelsestidspunkt
                UpdatedAt = DateTimeOffset.UtcNow
            };

            var saved = await _repository.SaveAsync(
                deviceStatus);

            return ToResponse(saved);
        }

        // US18 – Hent seneste enhedsstatus
        public async Task<DeviceStatusResponse?>
            GetLatestStatusAsync()
        {
            var status = await _repository.GetLatestAsync();

            if (status == null)
                return null;

            return ToResponse(status);
        }

        // US21 – Implementeres senere
        public Task<bool> IsDeviceConnectedAsync()
        {
            throw new NotImplementedException();
        }

        private static DeviceStatusResponse ToResponse(
            DeviceStatus status)
        {
            return new DeviceStatusResponse
            {
                IsWaterTankEmpty = status.IsWaterTankEmpty,
                IsPumpRunning = status.IsPumpRunning,
                IsGrowLightOn = status.IsGrowLightOn,

                IsSoilSensorConnected =
                    status.IsSoilSensorConnected,

                IsLightSensorConnected =
                    status.IsLightSensorConnected,

                UpdatedAt = status.UpdatedAt
            };
        }
    }
}
