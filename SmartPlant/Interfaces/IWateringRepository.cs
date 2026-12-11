using SmartPlantApi.Models;

namespace SmartPlantApi.Interfaces
{
    public interface IWateringRepository
    {
        Task<WateringEvent> AddAsync(
            WateringEvent wateringEvent);

        Task<List<WateringEvent>> GetHistoryAsync(
            int plantId);

        Task<WateringEvent?> GetLatestAsync(
            int plantId);

        Task<WateringEvent?> GetByCommandIdAsync(
            int commandId);
    }
}