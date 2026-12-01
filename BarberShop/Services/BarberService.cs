using AutoMapper;
using BarberShop.Data;
using BarberShop.DTO;
using BarberShop.Exceptions;
using BarberShop.Models;
using Microsoft.EntityFrameworkCore;

namespace BarberShop.Services
{
    public class BarberService : IBarberService
    {
        private readonly BarberContext _context;
        private readonly IMapper _mapper;

        public BarberService(BarberContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }
        public async Task<BarberReadDTO> CreateAsync(BarberUpsertDTO dto)
        {
            var barber = _mapper.Map<Barber>(dto);

            _context.Barbers.Add(barber);
            await _context.SaveChangesAsync();
            return _mapper.Map<BarberReadDTO>(barber);
        }

        public async Task DeleteAsync(Guid id)
        {
            var barber = await GetBarberByIdAsync(id);
            _context.Barbers.Remove(barber);
            await _context.SaveChangesAsync();
        }

        public async Task<List<BarberReadDTO>> GetAllAsync()
        {
            var barbers = await _context.Barbers
                .AsNoTracking()
                .Where(b => !b.IsDeleted)
                .ToListAsync();
            return _mapper.Map<List<BarberReadDTO>>(barbers);
        }

        public async Task<BarberReadDTO> GetByIdAsync(Guid id)
        {
            var barber = await GetBarberByIdAsync(id);
            return _mapper.Map<BarberReadDTO>(barber);
        }

        public async Task<BarberReadDTO> UpdateAsync(Guid id, BarberUpsertDTO dto)
        {
            var barber = await GetBarberByIdAsync(id);

            _mapper.Map(dto, barber);

            await _context.SaveChangesAsync();
            return _mapper.Map<BarberReadDTO>(barber);
        }

        public async Task<List<TreatmentReadDTO>> GetBarberTreatmentsAsync(Guid barberId)
        {
            var treatments = await _context.Barbers
                .AsNoTracking()
                .Where(b => b.Id == barberId && !b.IsDeleted)
                .Select(b => b.Treatments.Where(t => !t.IsDeleted).ToList())
                .SingleOrDefaultAsync() ?? throw new EntityNotFoundException("Barber", $"Barber with id {barberId} was not found.");



            return _mapper.Map<List<TreatmentReadDTO>>(treatments);
            
        }

        public async Task<List<TreatmentReadDTO>> AddTreatmentToBarberAsync(Guid barberId, Guid treatmentId)
        {
            var barber = await GetBarberWithTreatmentsAsync(barberId);

            var treatment = await _context.Treatments
                .Where(t => t.Id == treatmentId && !t.IsDeleted)
                .SingleOrDefaultAsync() ?? throw new EntityNotFoundException("Treatment", $"Treatment with id {treatmentId} was not found.");


            if (barber.Treatments.Any(t => t.Id == treatmentId))
                throw new EntityAlreadyExistsException("BarberTreatment", $"Treatment with id {treatmentId} is already assigned to barber with id {barberId}.");


            barber.Treatments.Add(treatment);
            await _context.SaveChangesAsync();

            var treatments = barber.Treatments.Where(t => !t.IsDeleted).ToList();
            return _mapper.Map<List<TreatmentReadDTO>>(treatments);
        }

        public async Task RemoveTreatmentFromBarberAsync(Guid barberId, Guid treatmentId)
        {
            var barber = await GetBarberWithTreatmentsAsync(barberId);

            var treatment = barber.Treatments.FirstOrDefault(t => t.Id == treatmentId);
            if (treatment is null)
                throw new EntityNotFoundException("BarberTreatment", $"Treatment with id {treatmentId} is not assigned to barber with id {barberId}.");


            barber.Treatments.Remove(treatment);
            await _context.SaveChangesAsync();
        }




        private async Task<Barber> GetBarberByIdAsync(Guid id)
        {
            return await _context.Barbers
                .Where(b => b.Id == id && !b.IsDeleted)
                .SingleOrDefaultAsync() ?? throw new EntityNotFoundException("Barber", $"Barber with id {id} was not found.");
        }

        private async Task<Barber> GetBarberWithTreatmentsAsync(Guid id)
        {
            return await _context.Barbers
                .Include(b => b.Treatments)
                .Where(b => b.Id == id && !b.IsDeleted)
                .SingleOrDefaultAsync() ?? throw new EntityNotFoundException("Barber", $"Barber with id {id} was not found.");
            
        }
    }
}
