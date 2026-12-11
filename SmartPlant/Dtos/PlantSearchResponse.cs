namespace SmartPlantApi.Dtos
{
    public class PlantSearchResponse
    {
        public string ExternalPlantId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? ScientificName { get; set; }
        public string? ImageUrl { get; set; }
    }
}