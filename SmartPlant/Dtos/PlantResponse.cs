namespace SmartPlantApi.Dtos
{
    public class PlantResponse
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;
        public string? ScientificName { get; set; }

        public string WateringNeeds { get; set; } = string.Empty;
        public string LightNeeds { get; set; } = string.Empty;

        public string? CareDescription { get; set; }
        public string? ImageUrl { get; set; }

        public bool IsActive { get; set; }
    }
}