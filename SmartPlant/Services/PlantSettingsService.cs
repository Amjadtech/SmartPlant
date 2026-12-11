
using SmartPlantApi.Dtos;
using SmartPlantApi.Interfaces;
using SmartPlantApi.Models;

namespace SmartPlantApi.Services
{
    public class PlantSettingsService
    {
        private readonly IPlantRepository _plantRepository;
        private readonly IPlantSettingsRepository _settingsRepository;

        public PlantSettingsService(
            IPlantRepository plantRepository,
            IPlantSettingsRepository settingsRepository)
        {
            _plantRepository = plantRepository;
            _settingsRepository = settingsRepository;
        }

        // ==========================================
        // US12 – Hent indstillinger for aktiv plante
        // ==========================================

        public async Task<PlantSettingsResponse?>
            GetActiveSettingsAsync()
        {
            var activePlant =
                await _plantRepository.GetActivePlantAsync();

            if (activePlant == null)
                return null;

            var settings =
                await _settingsRepository.GetByPlantIdAsync(
                    activePlant.Id);

            if (settings == null)
            {
                settings = await CreateDefaultSettingsAsync(
                    activePlant.Id);
            }

            return ToResponse(settings);
        }

        // ==========================================
        // US12 – Opret standardindstillinger
        // ==========================================

        public async Task<PlantSettings> CreateDefaultSettingsAsync(
            int plantId)
        {
            var existing =
                await _settingsRepository.GetByPlantIdAsync(plantId);

            if (existing != null)
                return existing;

            var plant =
                await _plantRepository.GetByIdAsync(plantId);

            if (plant == null)
                throw new KeyNotFoundException(
                    "Planten blev ikke fundet.");

            double threshold =
                CalculateMoistureThreshold(plant.WateringNeeds);

            var settings = new PlantSettings
            {
                PlantId = plant.Id,

                MinSoilMoisturePercent = threshold,

                // US19 beregner lysgrænserne,
                // når planten aktiveres.
                MinLightLevelLux = 0,
                MaxLightLevelLux = 0,

                WateringDurationSeconds = 2,
                WateringCooldownMinutes = 10,

                IsAutomaticWateringEnabled = threshold > 0,
                IsAutomaticLightEnabled = false,

                IsMoistureThresholdManuallySet = false,

                UpdatedAt = DateTimeOffset.UtcNow
            };

            settings.Validate();

            return await _settingsRepository.AddAsync(settings);
        }

        // ==========================================
        // US12 – Beregn jordfugtighedsgrænse
        // ==========================================

        public double CalculateMoistureThreshold(
            string wateringNeeds)
        {
            if (string.IsNullOrWhiteSpace(wateringNeeds))
            {
                throw new ArgumentException(
                    "Plantens vandingsbehov mangler.");
            }

            return wateringNeeds.Trim().ToLowerInvariant() switch
            {
                "frequent" => 55,
                "average" => 40,
                "minimum" => 25,
                "none" => 0,

                _ => throw new ArgumentException(
                    $"Ukendt vandingsbehov: {wateringNeeds}")
            };
        }

        // ==========================================
        // US12 + US17 – Automatisk fugtighedsgrænse
        // ==========================================

        public async Task UpdateAutomaticMoistureThresholdAsync(
            int plantId)
        {
            var plant =
                await _plantRepository.GetByIdAsync(plantId);

            if (plant == null)
            {
                throw new KeyNotFoundException(
                    "Planten blev ikke fundet.");
            }

            var settings =
                await _settingsRepository.GetByPlantIdAsync(plantId);

            if (settings == null)
            {
                await CreateDefaultSettingsAsync(plantId);
                return;
            }

            // US17 – Bevar den manuelle grænse
            if (settings.IsMoistureThresholdManuallySet)
            {
                return;
            }

            double threshold =
                CalculateMoistureThreshold(plant.WateringNeeds);

            bool enabled = threshold > 0;

            if (settings.MinSoilMoisturePercent == threshold &&
                settings.IsAutomaticWateringEnabled == enabled)
            {
                return;
            }

            settings.MinSoilMoisturePercent = threshold;
            settings.IsAutomaticWateringEnabled = enabled;
            settings.UpdatedAt = DateTimeOffset.UtcNow;

            settings.Validate();

            await _settingsRepository.UpdateAsync(settings);
        }

        // ==========================================
        // US17 – Manuel jordfugtighedsgrænse
        // ==========================================

        public async Task<PlantSettingsResponse>
            UpdateMoistureThresholdAsync(double threshold)
        {
            if (!double.IsFinite(threshold) ||
                threshold < 0 ||
                threshold > 100)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(threshold),
                    "Grænsen skal være mellem 0 og 100 %.");
            }

            var activePlant =
                await _plantRepository.GetActivePlantAsync();

            if (activePlant == null)
            {
                throw new KeyNotFoundException(
                    "Ingen aktiv plante er valgt.");
            }

            var settings =
                await _settingsRepository.GetByPlantIdAsync(
                    activePlant.Id);

            if (settings == null)
            {
                throw new KeyNotFoundException(
                    "Planteindstillingerne blev ikke fundet.");
            }

            settings.MinSoilMoisturePercent = threshold;

            // Beskyt værdien mod US12's beregning
            settings.IsMoistureThresholdManuallySet = true;

            settings.UpdatedAt = DateTimeOffset.UtcNow;

            settings.Validate();

            await _settingsRepository.UpdateAsync(settings);

            return ToResponse(settings);
        }

        // ==========================================
        // US19 – Beregn lysgrænser fra Perenual
        // ==========================================

        public (
            double MinLightLevelLux,
            double MaxLightLevelLux
        ) CalculateLightThresholds(string lightNeeds)
        {
            if (string.IsNullOrWhiteSpace(lightNeeds))
            {
                throw new ArgumentException(
                    "Plantens lysbehov mangler.");
            }

            // Perenual kan returnere forskellige
            // skrivemåder, f.eks. "full sun",
            // "full_sun" eller "Part shade".
            string normalized = lightNeeds
                .Trim()
                .ToLowerInvariant()
                .Replace("_", " ")
                .Replace("-", " ")
                .Replace("/", " ");

            normalized = string.Join(
                " ",
                normalized.Split(
                    ' ',
                    StringSplitOptions.RemoveEmptyEntries)
            );

            // Foreløbige simulationsgrænser.
            // Skal kalibreres til fysisk hardware.
            return normalized switch
            {
                "full sun" => (1000, 2000),

                "part sun" => (600, 1200),
                "partial sun" => (600, 1200),
                "sun part shade" => (600, 1200),
                "part sun part shade" => (600, 1200),

                "part shade" => (350, 750),
                "partial shade" => (350, 750),

                "full shade" => (150, 350),
                "shade" => (150, 350),

                _ => throw new ArgumentException(
                    $"Ukendt lysbehov fra plante-API: {lightNeeds}")
            };
        }

        // ==========================================
        // US19 – Gem automatiske lysgrænser i SQL
        // ==========================================

        public async Task UpdateAutomaticLightThresholdAsync(
            int plantId)
        {
            // 1. Find planten
            var plant =
                await _plantRepository.GetByIdAsync(plantId);

            if (plant == null)
            {
                throw new KeyNotFoundException(
                    "Planten blev ikke fundet.");
            }

            // 2. Beregn grænser ud fra plantetype
            var (minLux, maxLux) =
                CalculateLightThresholds(plant.LightNeeds);

            // 3. Hent eksisterende planteindstillinger
            var settings =
                await _settingsRepository.GetByPlantIdAsync(plantId);

            if (settings == null)
            {
                settings = await CreateDefaultSettingsAsync(
                    plantId);
            }

            // 4. Undgå unødvendig databaseopdatering
            if (settings.MinLightLevelLux == minLux &&
                settings.MaxLightLevelLux == maxLux &&
                settings.IsAutomaticLightEnabled)
            {
                return;
            }

            // 5. Gem de nye lysgrænser
            settings.MinLightLevelLux = minLux;
            settings.MaxLightLevelLux = maxLux;

            // US18 – Aktivér automatisk vækstlys
            settings.IsAutomaticLightEnabled = true;

            settings.UpdatedAt = DateTimeOffset.UtcNow;

            settings.Validate();

            await _settingsRepository.UpdateAsync(settings);
        }

        // ==========================================
        // US12 + US17 + US19 – Response DTO
        // ==========================================

        private static PlantSettingsResponse ToResponse(
            PlantSettings settings)
        {
            return new PlantSettingsResponse
            {
                PlantId = settings.PlantId,

                MinSoilMoisturePercent =
                    settings.MinSoilMoisturePercent,

                MinLightLevelLux =
                    settings.MinLightLevelLux,

                MaxLightLevelLux =
                    settings.MaxLightLevelLux,

                WateringDurationSeconds =
                    settings.WateringDurationSeconds,

                WateringCooldownMinutes =
                    settings.WateringCooldownMinutes,

                IsAutomaticWateringEnabled =
                    settings.IsAutomaticWateringEnabled,

                IsAutomaticLightEnabled =
                    settings.IsAutomaticLightEnabled
            };
        }
    }
}
