using SmartPlantApi.Dtos;
using SmartPlantApi.Interfaces;
using SmartPlantApi.Models;

namespace SmartPlantApi.Services
{
    public class LightControlService
    {
        private readonly ISensorReadingRepository _sensorRepository;
        private readonly IPlantRepository _plantRepository;
        private readonly IPlantSettingsRepository _settingsRepository;
        private readonly IDeviceStatusRepository _deviceStatusRepository;

        public LightControlService(
            ISensorReadingRepository sensorRepository,
            IPlantRepository plantRepository,
            IPlantSettingsRepository settingsRepository,
            IDeviceStatusRepository deviceStatusRepository)
        {
            _sensorRepository = sensorRepository;
            _plantRepository = plantRepository;
            _settingsRepository = settingsRepository;
            _deviceStatusRepository = deviceStatusRepository;
        }

        public string EvaluateLightLevel(
            double lightLevelLux,
            PlantSettings settings)
        {
            throw new NotImplementedException();
        }

        public Task<LightStatusResponse?> GetLightStatusAsync()
        {
            throw new NotImplementedException();
        }
    }
}