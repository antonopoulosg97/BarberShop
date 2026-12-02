using BarberShop.DTO;

namespace BarberShop.Services
{
    public interface IAppointmentService
    {
        Task<AppointmentReadDTO> CreateAsync(AppointmentCreateDTO dto);
        Task<AppointmentReadDTO> GetByIdAsync(Guid id);

    }
}
