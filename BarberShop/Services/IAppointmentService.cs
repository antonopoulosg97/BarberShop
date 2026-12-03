using BarberShop.DTO;

namespace BarberShop.Services
{
    public interface IAppointmentService
    {
        Task<AppointmentReadDTO> CreateAsync(AppointmentCreateDTO dto);
        Task<AppointmentReadDTO> GetByIdAsync(Guid id);
        Task<AppointmentReadDTO> CancelAsync(Guid id);
        Task<AppointmentReadDTO> CompleteAsync(Guid id);
        Task<List<AppointmentReadDTO>> GetByBarberAndDateAsync(Guid barberId, DateOnly date);
        Task<List<AppointmentReadDTO>> GetByDateAsync(DateOnly date);
    }
}
