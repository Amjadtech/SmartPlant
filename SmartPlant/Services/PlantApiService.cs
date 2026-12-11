
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using SmartPlantApi.Dtos;

namespace SmartPlantApi.Services
{
    public class PlantApiService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        public PlantApiService(
            HttpClient httpClient,
            IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;
        }

        // ==========================================
        // US09 - Søg efter planter i Perenual
        // ==========================================
        public async Task<List<PlantSearchResponse>> SearchPlantsAsync(
            string query)
        {
            if (string.IsNullOrWhiteSpace(query) || query.Length > 100)
            {
                throw new ArgumentException(
                    "Indtast et plantenavn på højst 100 tegn.");
            }

            var apiKey = _configuration["Perenual:ApiKey"];

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException(
                    "Perenual API-nøgle mangler.");
            }

            var url =
                "https://perenual.com/api/v2/species-list" +
                $"?key={Uri.EscapeDataString(apiKey)}" +
                $"&q={Uri.EscapeDataString(query.Trim())}";

            using var response = await _httpClient.GetAsync(url);

            response.EnsureSuccessStatusCode();

            await using var stream =
                await response.Content.ReadAsStreamAsync();

            using var document =
                await JsonDocument.ParseAsync(stream);

            var root = document.RootElement;

            if (!root.TryGetProperty("data", out var data) ||
                data.ValueKind != JsonValueKind.Array)
            {
                throw new JsonException(
                    "Ugyldigt svar fra plante-API'et.");
            }

            var plants = new List<PlantSearchResponse>();

            foreach (var item in data.EnumerateArray())
            {
                if (!item.TryGetProperty("id", out var idElement) ||
                    !idElement.TryGetInt32(out int id) ||
                    id <= 0)
                {
                    continue;
                }

                string? scientificName = null;

                if (item.TryGetProperty(
                    "scientific_name", out var scientific))
                {
                    if (scientific.ValueKind == JsonValueKind.Array)
                    {
                        scientificName = scientific.EnumerateArray()
                            .Where(x => x.ValueKind == JsonValueKind.String)
                            .Select(x => x.GetString())
                            .FirstOrDefault();
                    }
                    else if (scientific.ValueKind == JsonValueKind.String)
                    {
                        scientificName = scientific.GetString();
                    }
                }

                string? name = GetString(item, "common_name");
                string? imageUrl = null;

                if (item.TryGetProperty(
                    "default_image", out var image) &&
                    image.ValueKind == JsonValueKind.Object)
                {
                    imageUrl =
                        GetString(image, "medium_url") ??
                        GetString(image, "small_url") ??
                        GetString(image, "thumbnail");
                }

                plants.Add(new PlantSearchResponse
                {
                    ExternalPlantId = id.ToString(),
                    Name = name ?? scientificName ?? "Ukendt plante",
                    ScientificName = scientificName,
                    ImageUrl = imageUrl
                });
            }

            return plants;
        }

        // ==========================================
        // Hjælpemetode til JSON
        // ==========================================
        private static string? GetString(
            JsonElement element,
            string property)
        {
            if (element.TryGetProperty(property, out var value) &&
                value.ValueKind == JsonValueKind.String)
            {
                return value.GetString();
            }

            return null;
        }

        // ==========================================
        // Hent plantedetaljer fra Perenual
        // ==========================================
        public async Task<PlantDetailsResponse?> GetPlantDetailsAsync(
            string externalPlantId)
        {
            if (!int.TryParse(externalPlantId, out int plantId) ||
                plantId <= 0)
            {
                throw new ArgumentException("Ugyldigt plante-ID.");
            }

            var apiKey = _configuration["Perenual:ApiKey"];

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException(
                    "Perenual API-nøgle mangler.");
            }

            var url =
                $"https://perenual.com/api/v2/species/details/{plantId}" +
                $"?key={Uri.EscapeDataString(apiKey)}";

            using var response = await _httpClient.GetAsync(url);

            if (response.StatusCode ==
                System.Net.HttpStatusCode.NotFound)
            {
                return null;
            }

            response.EnsureSuccessStatusCode();

            await using var stream =
                await response.Content.ReadAsStreamAsync();

            using var document =
                await JsonDocument.ParseAsync(stream);

            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                throw new JsonException("Ugyldigt plantesvar.");
            }

            static string? ReadText(
                JsonElement element,
                string property)
            {
                return element.TryGetProperty(property, out var value) &&
                       value.ValueKind == JsonValueKind.String
                    ? value.GetString()
                    : null;
            }

            string? scientificName = null;

            if (root.TryGetProperty(
                "scientific_name", out var scientific))
            {
                if (scientific.ValueKind == JsonValueKind.Array)
                {
                    scientificName = scientific.EnumerateArray()
                        .Where(x => x.ValueKind == JsonValueKind.String)
                        .Select(x => x.GetString())
                        .FirstOrDefault();
                }
                else if (scientific.ValueKind == JsonValueKind.String)
                {
                    scientificName = scientific.GetString();
                }
            }

            string? name =
                ReadText(root, "common_name") ?? scientificName;

            string? wateringNeeds = ReadText(root, "watering");
            string? lightNeeds = null;

            if (root.TryGetProperty("sunlight", out var sunlight))
            {
                if (sunlight.ValueKind == JsonValueKind.String)
                {
                    lightNeeds = sunlight.GetString();
                }
                else if (sunlight.ValueKind == JsonValueKind.Array)
                {
                    lightNeeds = string.Join(
                        ", ",
                        sunlight.EnumerateArray()
                            .Where(x => x.ValueKind == JsonValueKind.String)
                            .Select(x => x.GetString())
                            .Where(x => !string.IsNullOrWhiteSpace(x))
                    );
                }
            }

            // Gem ikke opdigtede plantebehov
            if (string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(wateringNeeds) ||
                string.IsNullOrWhiteSpace(lightNeeds))
            {
                throw new JsonException(
                    "Plante-API'et mangler obligatoriske plejeoplysninger.");
            }

            string? imageUrl = null;

            if (root.TryGetProperty(
                "default_image", out var image) &&
                image.ValueKind == JsonValueKind.Object)
            {
                imageUrl =
                    ReadText(image, "medium_url") ??
                    ReadText(image, "small_url") ??
                    ReadText(image, "thumbnail");
            }

            return new PlantDetailsResponse
            {
                ExternalPlantId = plantId.ToString(),
                Name = name,
                ScientificName = scientificName,
                WateringNeeds = wateringNeeds,
                LightNeeds = lightNeeds,
                CareDescription = ReadText(root, "description"),
                ImageUrl = imageUrl
            };
        }

        // ==========================================
        // US22 - Kontrollér forbindelse til Perenual
        // ==========================================
        public async Task<bool> CheckAvailabilityAsync()
        {
            string? apiKey =
                _configuration["Perenual:ApiKey"];

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return false;
            }

            string url =
                "https://perenual.com/api/v2/species-list" +
                $"?key={Uri.EscapeDataString(apiKey)}" +
                "&q=rose";

            // Maksimalt 5 sekunder til forbindelsestjek
            using var timeout =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(5)
                );

            try
            {
                using var response = await _httpClient.GetAsync(
                    url,
                    timeout.Token
                );

                if (!response.IsSuccessStatusCode)
                {
                    return false;
                }

                await using var stream =
                    await response.Content.ReadAsStreamAsync(
                        timeout.Token
                    );

                using var document =
                    await JsonDocument.ParseAsync(
                        stream,
                        cancellationToken: timeout.Token
                    );

                var root = document.RootElement;

                // Kontrollér at Perenual returnerer
                // det forventede JSON-format.
                if (root.ValueKind != JsonValueKind.Object)
                {
                    return false;
                }

                if (!root.TryGetProperty("data", out var data))
                {
                    return false;
                }

                return data.ValueKind == JsonValueKind.Array;
            }
            catch (HttpRequestException)
            {
                return false;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }
}
