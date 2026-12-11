
using SmartPlantApi.Dtos;
using SmartPlantApi.Interfaces;
using SmartPlantApi.Models;

namespace SmartPlantApi.Services
{
    public class PlantService
    {
        private readonly IPlantRepository _plantRepository;
        private readonly PlantApiService _plantApiService;
        private readonly PlantSettingsService _plantSettingsService;

        public PlantService(
            IPlantRepository plantRepository,
            PlantApiService plantApiService,
            PlantSettingsService plantSettingsService)
        {
            _plantRepository = plantRepository;
            _plantApiService = plantApiService;
            _plantSettingsService = plantSettingsService;
        }

        // ==========================================
        // US10 – Hent alle planter
        // ==========================================
        public async Task<List<PlantResponse>> GetAllPlantsAsync()
        {
            var plants = await _plantRepository.GetAllAsync();

            return plants.Select(ToResponse).ToList();
        }

        // ==========================================
        // US10 – Hent plante efter ID
        // ==========================================
        public async Task<PlantResponse?> GetPlantByIdAsync(int id)
        {
            var plant = await _plantRepository.GetByIdAsync(id);

            return plant == null ? null : ToResponse(plant);
        }

        // ==========================================
        // US10 – Tilføj plante
        // ==========================================
        public async Task<PlantResponse> AddPlantAsync(
            CreatePlantRequest request)
        {
            if (request == null ||
                string.IsNullOrWhiteSpace(request.ExternalPlantId))
            {
                throw new ArgumentException(
                    "Du skal vælge en plante.");
            }

            var externalId = request.ExternalPlantId.Trim();

            // Undgå at gemme samme plante flere gange
            var existing = await _plantRepository.GetAllAsync();

            if (existing.Any(p =>
                p.ExternalPlantId.Equals(
                    externalId,
                    StringComparison.OrdinalIgnoreCase)))
            {
                throw new ArgumentException(
                    "Planten er allerede tilføjet.");
            }

            // Hent planteoplysninger fra Perenual
            var details =
                await _plantApiService.GetPlantDetailsAsync(externalId);

            if (details == null)
            {
                throw new KeyNotFoundException(
                    "Planten blev ikke fundet i plante-API'et.");
            }

            var plant = new Plant
            {
                ExternalPlantId = details.ExternalPlantId,
                Name = details.Name,
                ScientificName = details.ScientificName,
                ImageUrl = details.ImageUrl,
                WateringNeeds = details.WateringNeeds,
                LightNeeds = details.LightNeeds,
                CareDescription = details.CareDescription,
                IsActive = false,
                CreatedAt = DateTimeOffset.UtcNow
            };

            plant.Validate();

            var saved = await _plantRepository.AddAsync(plant);

            return ToResponse(saved);
        }

        // ==========================================
        // US10 – Omdan Plant til PlantResponse
        // ==========================================
        private static PlantResponse ToResponse(Plant plant)
        {
            return new PlantResponse
            {
                Id = plant.Id,
                Name = plant.Name,
                ScientificName = plant.ScientificName,
                ImageUrl = plant.ImageUrl,
                WateringNeeds = plant.WateringNeeds,
                LightNeeds = plant.LightNeeds,
                CareDescription = plant.CareDescription,
                IsActive = plant.IsActive
            };
        }

        // ==========================================
        // US11 – Hent aktiv plante
        // ==========================================
        public async Task<PlantResponse?> GetActivePlantAsync()
        {
            var plant = await _plantRepository.GetActivePlantAsync();

            return plant == null ? null : ToResponse(plant);
        }

        // ==========================================
        // US11 + US12 + US17 + US19
        // Vælg aktiv plante og opdater indstillinger
        // ==========================================
        public async Task SetActivePlantAsync(int plantId)
        {
            // US11 – Valider plante-ID
            if (plantId <= 0)
            {
                throw new ArgumentException(
                    "Ugyldigt plante-ID.");
            }

            // US11 – Find planten
            var plant = await _plantRepository.GetByIdAsync(plantId);

            if (plant == null)
            {
                throw new KeyNotFoundException(
                    "Planten blev ikke fundet.");
            }

            // US12 + US17
            // Beregn automatisk jordfugtighedsgrænse.
            // Manuel grænse fra US17 bliver ikke overskrevet.
            await _plantSettingsService
                .UpdateAutomaticMoistureThresholdAsync(plantId);

            // US19
            // Beregn og gem plantens lysgrænser ud fra
            // LightNeeds fra det eksterne plante-API.
            await _plantSettingsService
                .UpdateAutomaticLightThresholdAsync(plantId);

            // US11 – Aktivér planten
            await _plantRepository.SetActivePlantAsync(plantId);
        }
    }
}
