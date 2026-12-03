using BarberShop.DTO;
using BarberShop.Enums;

namespace BarberShop.Services
{
    public interface ITimeOffService
    {
        Task DeleteAsync(Guid barberId, Guid id);
        Task<TimeOffReadDTO> CreateAsync(Guid barberId, TimeOffCreateDTO dto);
        Task<TimeOffReadDTO> GetByIdAsync(Guid barberId, Guid id);
        Task<List<TimeOffReadDTO>> GetAllAsync(int year, TimeOffSortBy? sortBy);
        Task<List<TimeOffReadDTO>> GetByBarberAsync(Guid barberId);
    }
}
