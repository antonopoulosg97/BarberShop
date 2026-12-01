using AutoMapper;
using BarberShop.Core;
using BarberShop.Data;
using BarberShop.DTO;
using BarberShop.Enums;
using BarberShop.Exceptions;
using BarberShop.Models;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace BarberShop.Services
{
    public class CustomerService : ICustomerService
    {
        private readonly IMapper _mapper;
        private readonly BarberContext _context;

        public CustomerService(IMapper mapper, BarberContext context)
        {
            _mapper = mapper;
            _context = context;
        }
        public async Task<CustomerReadDTO> CreateAsync(CustomerUpsertDTO dto)
        {
            if (await _context.Customers.AnyAsync(c => c.Email == dto.Email && !c.IsDeleted)) 
                throw new EntityAlreadyExistsException("CustomerEmail","Customer's email already used.");

            var customer = _mapper.Map<Customer>(dto);
            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            return _mapper.Map<CustomerReadDTO>(customer);
        }

        public async Task DeleteAsync(Guid id)
        {
            var customer = await GetCustomerByIdAsync(id);
            _context.Customers.Remove(customer);
            await _context.SaveChangesAsync();
        }

        public async Task<PaginatedResult<CustomerReadDTO>> GetAllAsync(int pageNumber, int pageSize, CustomerSortBy? sortBy, bool descending)
        {
            var sort = sortBy ?? CustomerSortBy.Lastname;
            var query = _context.Customers
                .AsNoTracking()
                .Where(c => !c.IsDeleted);

            var totalRecords = await query.CountAsync();

            Expression<Func<Customer, string>> keySelector = sort switch
            {
                CustomerSortBy.Firstname => c => c.Firstname,
                CustomerSortBy.Email => c => c.Email,
                _ => c => c.Lastname
            };

            var ordered = descending
                ? query.OrderByDescending(keySelector)
                : query.OrderBy(keySelector);

            var customers = await ordered
                .ThenBy(c => c.Id)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new PaginatedResult<CustomerReadDTO>(
                _mapper.Map<List<CustomerReadDTO>>(customers),
                totalRecords,
                pageNumber,
                pageSize);
        }

        public async Task<CustomerReadDTO> GetByIdAsync(Guid id)
        {
            var customer = await GetCustomerByIdAsync(id);
            return _mapper.Map<CustomerReadDTO>(customer);
        }

        public async Task<CustomerReadDTO> UpdateAsync(Guid id, CustomerUpsertDTO dto)
        {
            

            var customer = await GetCustomerByIdAsync(id);
            if (await _context.Customers.AnyAsync(c => c.Email == dto.Email && !c.IsDeleted && c.Id != id))
                throw new EntityAlreadyExistsException("CustomerEmail", "Customer's email already used.");
            _mapper.Map(dto, customer);

            await _context.SaveChangesAsync();
            return _mapper.Map<CustomerReadDTO>(customer);
        }


        private async Task<Customer> GetCustomerByIdAsync(Guid id)
        {
            return await _context.Customers
                .Where(c => c.Id == id && !c.IsDeleted)
                .SingleOrDefaultAsync() ?? throw new EntityNotFoundException("Customer", $"Customer with id {id} was not found.");
        }

    }
}
