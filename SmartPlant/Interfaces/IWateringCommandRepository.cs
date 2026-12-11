using SmartPlantApi.Models;

namespace SmartPlantApi.Interfaces
{
    public interface IWateringCommandRepository
    {
        Task<WateringCommand> AddAsync(
            WateringCommand command);

        Task<WateringCommand?> GetByIdAsync(
            int id);

        Task<List<WateringCommand>> GetPendingAsync();

        Task<WateringCommand?> ClaimNextAsync();

        Task UpdateAsync(WateringCommand command);
    }
}