using BarberShop.DTO;

namespace BarberShop.Services
{
    public interface IBarberService
    {
        Task<BarberReadDTO> GetByIdAsync(Guid id);
        Task<List<BarberReadDTO>> GetAllAsync();
        Task<BarberReadDTO> CreateAsync(BarberUpsertDTO dto);
        Task<BarberReadDTO> UpdateAsync(Guid id, BarberUpsertDTO dto);
        Task DeleteAsync(Guid id);

    
        Task<List<TreatmentReadDTO>> GetBarberTreatmentsAsync(Guid barberId);
        Task<List<TreatmentReadDTO>> AddTreatmentToBarberAsync(Guid barberId, Guid treatmentId);
        Task RemoveTreatmentFromBarberAsync(Guid barberId, Guid treatmentId);

    }
}
