namespace SmartPlantApi.Dtos
{
    public class CompleteWateringCommandRequest
    {
        public bool Success { get; set; }

        public DateTimeOffset CompletedAt { get; set; }

        public int DurationSeconds { get; set; }
    }
}