using BarberShop.Core;
using BarberShop.DTO;
using BarberShop.Enums;

namespace BarberShop.Services
{
    public interface ICustomerService
    {
        Task<CustomerReadDTO> GetByIdAsync(Guid id);
        Task<PaginatedResult<CustomerReadDTO>> GetAllAsync(int pageNumber, int pageSize, CustomerSortBy? sortBy, bool descending);
        Task<CustomerReadDTO> CreateAsync(CustomerUpsertDTO dto);
        Task<CustomerReadDTO> UpdateAsync(Guid id, CustomerUpsertDTO dto);
        Task DeleteAsync(Guid id);
    }
}
