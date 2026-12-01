using AutoMapper;
using BarberShop.Configuration;
using BarberShop.Data;
using BarberShop.DTO;
using BarberShop.Exceptions;
using BarberShop.Models;
using Microsoft.EntityFrameworkCore;

namespace BarberShop.Services
{
    public class TreatmentService : ITreatmentService
    {
        private readonly IMapper _mapper;
        private readonly BarberContext _context;

        public TreatmentService(
            BarberContext context,
            IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<TreatmentReadDTO> CreateAsync(TreatmentUpsertDTO dto )
        {
            ValidateDuration(dto.DurationMin);
            var treatment = _mapper.Map<Treatment>(dto);

            _context.Treatments.Add(treatment);
            await _context.SaveChangesAsync();
            return _mapper.Map<TreatmentReadDTO>(treatment);
        }

        public async Task DeleteAsync(Guid id)
        {
            var treatment = await GetTreatmentByIdAsync(id);
            _context.Treatments.Remove(treatment);
            await _context.SaveChangesAsync();
        }

        public async Task<List<TreatmentReadDTO>> GetAllAsync()
        {
            var treatments = await _context.Treatments
                .AsNoTracking()
                .Where(t => !t.IsDeleted)
                .ToListAsync();
            return _mapper.Map<List<TreatmentReadDTO>>(treatments);
        }

        public async Task<TreatmentReadDTO> GetByIdAsync(Guid id)
        {
            var treatment = await GetTreatmentByIdAsync(id);
            return _mapper.Map<TreatmentReadDTO>(treatment);
        }

        public async Task<TreatmentReadDTO> UpdateAsync(Guid id, TreatmentUpsertDTO dto)
        {
            ValidateDuration(dto.DurationMin);
            var treatment = await GetTreatmentByIdAsync(id);

            _mapper.Map(dto, treatment);

            await _context.SaveChangesAsync();
            return _mapper.Map<TreatmentReadDTO>(treatment);
        }
          
        private async Task<Treatment> GetTreatmentByIdAsync(Guid id)
        {
            return await _context.Treatments
                .Where(t => t.Id == id && !t.IsDeleted)
                .SingleOrDefaultAsync() ?? throw new EntityNotFoundException("Treatment", $"The treatment with id {id} was not found.");
        }

        private static void ValidateDuration(int durationMin)
        {
            if (durationMin % BookingOptions.SlotMinutes != 0)
            {
                throw new InvalidArgumentException("Treatment",
                    $"Treatment duration must be a multiple of {BookingOptions.SlotMinutes}.");
            }
        }


    }

}
