namespace SmartPlantApi.Models
{
    public class Plant
    {
        public int Id { get; set; }
        public string ExternalPlantId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? ScientificName { get; set; }
        public string? ImageUrl { get; set; }
        public string WateringNeeds { get; set; } = string.Empty;
        public string LightNeeds { get; set; } = string.Empty;
        public string? CareDescription { get; set; }
        public bool IsActive { get; set; }
        public DateTimeOffset CreatedAt { get; set; }

        // Validation method to ensure the Plant object has valid data
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(ExternalPlantId) ||
                ExternalPlantId.Length > 100)
                throw new ArgumentException("Ugyldigt plante-ID.");

            if (string.IsNullOrWhiteSpace(Name) ||
                Name.Length > 200)
                throw new ArgumentException("Planten skal have et navn.");

            if (string.IsNullOrWhiteSpace(WateringNeeds))
                throw new ArgumentException("Vandingsbehov mangler.");

            if (string.IsNullOrWhiteSpace(LightNeeds))
                throw new ArgumentException("Lysbehov mangler.");

            if (CreatedAt == default)
                throw new ArgumentException("Oprettelsestidspunkt mangler.");
        }
    }
}