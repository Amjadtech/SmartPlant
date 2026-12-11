using SmartPlantApi.Models;

namespace SmartPlantApi.Interfaces
{
    public interface IPlantSettingsRepository
    {
        Task<PlantSettings?> GetByPlantIdAsync(
            int plantId);

        Task<PlantSettings> AddAsync(
            PlantSettings settings);

        Task UpdateAsync(PlantSettings settings);
    }
}