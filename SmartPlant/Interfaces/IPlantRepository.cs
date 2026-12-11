using SmartPlantApi.Models;

namespace SmartPlantApi.Interfaces
{
    public interface IPlantRepository
    {
        Task<List<Plant>> GetAllAsync();

        Task<Plant?> GetByIdAsync(int id);

        Task<Plant> AddAsync(Plant plant);

        Task UpdateAsync(Plant plant);

        Task<Plant?> GetActivePlantAsync();

        Task SetActivePlantAsync(int plantId);
    }
}