
using System;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Configuration;

using SmartPlantApi.Dtos;
using SmartPlantApi.Interfaces;
using SmartPlantApi.Models;

namespace SmartPlantApi.Services
{
    public class SystemStatusService
    {
        private readonly ISensorReadingRepository _sensorRepository;
        private readonly PlantSettingsService _settingsService;
        private readonly PlantApiService _plantApiService;
        private readonly DeviceStatusService _deviceStatusService;
        private readonly IConfiguration _configuration;

        // US22 - Cache for plante-API
        private static readonly SemaphoreSlim _plantApiLock =
            new(1, 1);

        private static bool? _cachedPlantApiAvailability;

        private static DateTimeOffset _plantApiCheckedAt =
            DateTimeOffset.MinValue;

        public SystemStatusService(
            ISensorReadingRepository sensorRepository,
            PlantSettingsService settingsService,
            PlantApiService plantApiService,
            DeviceStatusService deviceStatusService,
            IConfiguration configuration)
        {
            _sensorRepository = sensorRepository;
            _settingsService = settingsService;
            _plantApiService = plantApiService;
            _deviceStatusService = deviceStatusService;
            _configuration = configuration;
        }

        // ==========================================
        // US20 - Kritisk jordfugtighed
        // ==========================================
        public async Task<bool?> IsSoilMoistureCriticalAsync()
        {
            var settings =
                await _settingsService.GetActiveSettingsAsync();

            if (settings == null)
                return null;

            var reading = await _sensorRepository
                .GetLatestAsync(SensorType.SoilMoisture);

            if (reading == null)
                return null;

            double moisture = reading.Value;
            double threshold = settings.MinSoilMoisturePercent;

            if (!double.IsFinite(moisture) ||
                moisture < 0 ||
                moisture > 100)
            {
                return null;
            }

            return moisture < threshold;
        }

        // ==========================================
        // US21 - Mistet sensorforbindelse
        // ==========================================
        public async Task<bool> IsSensorConnectionLostAsync()
        {
            int timeoutSeconds = _configuration.GetValue<int>(
                "SensorMonitoring:TimeoutSeconds",
                30
            );

            if (timeoutSeconds <= 0)
                timeoutSeconds = 30;

            var latestReading = await _sensorRepository
                .GetLatestAsync(SensorType.SoilMoisture);

            return HasSensorConnectionTimedOut(
                latestReading?.RecordedAt,
                DateTimeOffset.UtcNow,
                timeoutSeconds
            );
        }

        // US21 - Testbar tidsberegning
        public static bool HasSensorConnectionTimedOut(
            DateTimeOffset? lastReadingAt,
            DateTimeOffset now,
            int timeoutSeconds)
        {
            if (!lastReadingAt.HasValue)
                return true;

            if (timeoutSeconds <= 0)
                timeoutSeconds = 30;

            TimeSpan age = now - lastReadingAt.Value;

            if (age < TimeSpan.Zero)
                return true;

            return age > TimeSpan.FromSeconds(timeoutSeconds);
        }

        // ==========================================
        // US22 - Eksternt plante-API
        // ==========================================
        public async Task<bool?> IsPlantApiAvailableAsync()
        {
            await _plantApiLock.WaitAsync();

            try
            {
                DateTimeOffset now = DateTimeOffset.UtcNow;

                TimeSpan cacheDuration =
                    _cachedPlantApiAvailability == false
                        ? TimeSpan.FromSeconds(30)
                        : TimeSpan.FromMinutes(5);

                if (_cachedPlantApiAvailability.HasValue &&
                    now - _plantApiCheckedAt < cacheDuration)
                {
                    return _cachedPlantApiAvailability;
                }

                bool available =
                    await _plantApiService.CheckAvailabilityAsync();

                _cachedPlantApiAvailability = available;
                _plantApiCheckedAt = DateTimeOffset.UtcNow;

                return available;
            }
            finally
            {
                _plantApiLock.Release();
            }
        }

        // ==========================================
        // US24 - Hent vandbeholderstatus
        // ==========================================
        public async Task<bool?> IsWaterTankEmptyAsync()
        {
            var status =
                await _deviceStatusService.GetLatestStatusAsync();

            if (status == null)
                return null;

            int timeoutSeconds = _configuration.GetValue<int>(
                "DeviceMonitoring:TimeoutSeconds",
                90
            );

            return GetFreshWaterTankStatus(
                status.IsWaterTankEmpty,
                status.UpdatedAt,
                DateTimeOffset.UtcNow,
                timeoutSeconds
            );
        }

        // ==========================================
        // US24 - Testbar tidsberegning
        // ==========================================
        public static bool? GetFreshWaterTankStatus(
            bool? isWaterTankEmpty,
            DateTimeOffset? updatedAt,
            DateTimeOffset now,
            int timeoutSeconds)
        {
            // Status eller tidspunkt mangler
            if (!isWaterTankEmpty.HasValue ||
                !updatedAt.HasValue)
            {
                return null;
            }

            // Standardtimeout: 90 sekunder
            if (timeoutSeconds <= 0)
                timeoutSeconds = 90;

            TimeSpan age = now - updatedAt.Value;

            // Ugyldigt fremtidigt tidspunkt
            if (age < TimeSpan.Zero)
                return null;

            // Status er for gammel
            if (age > TimeSpan.FromSeconds(timeoutSeconds))
                return null;

            return isWaterTankEmpty.Value;
        }

        // ==========================================
        // Samlet systemstatus
        // ==========================================
        public async Task<SystemStatusResponse>
            GetSystemStatusAsync()
        {
            bool? soilCritical =
                await IsSoilMoistureCriticalAsync();

            bool sensorConnectionLost =
                await IsSensorConnectionLostAsync();

            bool? plantApiAvailable =
                await IsPlantApiAvailableAsync();

            bool? waterTankEmpty =
                await IsWaterTankEmptyAsync();

            return new SystemStatusResponse
            {
                IsSoilMoistureCritical = soilCritical,

                IsSensorConnectionLost =
                    sensorConnectionLost,

                IsPlantApiAvailable =
                    plantApiAvailable,

                IsWaterTankEmpty =
                    waterTankEmpty,

                CheckedAt = DateTimeOffset.UtcNow
            };
        }
    }
}
