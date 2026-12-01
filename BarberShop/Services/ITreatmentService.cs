using BarberShop.DTO;

namespace BarberShop.Services
{
    public interface ITreatmentService
    {
        Task<TreatmentReadDTO> GetByIdAsync(Guid id);
        Task<List<TreatmentReadDTO>> GetAllAsync();
        Task<TreatmentReadDTO> CreateAsync(TreatmentUpsertDTO dto);
        Task<TreatmentReadDTO> UpdateAsync(Guid id,TreatmentUpsertDTO dto);
        Task DeleteAsync(Guid id);
    }
}
