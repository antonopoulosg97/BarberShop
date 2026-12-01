using BarberShop.DTO;

namespace BarberShop.Services
{
    public interface IWorkingHoursService
    {
        Task<WorkingHoursReadDTO> GetByIdAsync(Guid barberId, Guid id);
        Task<List<WorkingHoursReadDTO>> GetAllAsync(Guid barberId);
        Task<WorkingHoursReadDTO> CreateAsync(Guid barberId, WorkingHoursUpsertDTO dto);
        Task<WorkingHoursReadDTO> UpdateAsync(Guid barberId, Guid id, WorkingHoursUpsertDTO dto);
        Task DeleteAsync(Guid barberId, Guid id);
    }
}
