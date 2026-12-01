using AutoMapper;
using BarberShop.Configuration;
using BarberShop.Data;
using BarberShop.DTO;
using BarberShop.Exceptions;
using BarberShop.Models;
using Microsoft.EntityFrameworkCore;

namespace BarberShop.Services
{
    public class WorkingHoursService : IWorkingHoursService
    {
        private readonly IMapper _mapper;
        private readonly BarberContext _context;

        public WorkingHoursService(IMapper mapper, BarberContext context)
        {
            _mapper = mapper;
            _context = context;
        }

        public async Task<WorkingHoursReadDTO> CreateAsync(Guid barberId, WorkingHoursUpsertDTO dto)
        {
            await EnsureBarberExistsAsync(barberId);
            await ValidateAsync(barberId, dto, excludeId: null);

            var wh = _mapper.Map<WorkingHours>(dto);
            wh.BarberId = barberId;
            _context.WorkingHours.Add(wh);
            await _context.SaveChangesAsync();
            return _mapper.Map<WorkingHoursReadDTO>(wh);

        }

        public async Task DeleteAsync(Guid barberId, Guid id)
        {
            var wh = await GetWorkingHoursByIdAsync(barberId, id);
            _context.WorkingHours.Remove(wh);
            await _context.SaveChangesAsync();
        }

        public async Task<List<WorkingHoursReadDTO>> GetAllAsync(Guid barberId)
        {
            await EnsureBarberExistsAsync(barberId);
            var wh = await _context.WorkingHours
                            .AsNoTracking()
                            .Where(w => w.BarberId == barberId)
                            .OrderBy(w => w.DayOfWeek)
                            .ToListAsync();
            return _mapper.Map<List<WorkingHoursReadDTO>>(wh);

        }

        public async Task<WorkingHoursReadDTO> GetByIdAsync(Guid barberId, Guid id)
        {
            var wh = await GetWorkingHoursByIdAsync(barberId,id);
            return _mapper.Map<WorkingHoursReadDTO>(wh);
        }

        public async Task<WorkingHoursReadDTO> UpdateAsync(Guid barberId, Guid id, WorkingHoursUpsertDTO dto)
        {
            var wh = await GetWorkingHoursByIdAsync(barberId, id);

            await ValidateAsync(barberId, dto, excludeId: id);


            _mapper.Map(dto, wh);
            await _context.SaveChangesAsync();
            return _mapper.Map<WorkingHoursReadDTO>(wh);
        }



        private static bool IsOnSlotGrid(TimeOnly time)
        {
            return time.Minute % BookingOptions.SlotMinutes == 0;
        }

        private async Task<WorkingHours> GetWorkingHoursByIdAsync(Guid barberId, Guid id)
        {
            await EnsureBarberExistsAsync(barberId);

            return await _context.WorkingHours
                .Where(w => w.Id == id && w.BarberId == barberId)
                .SingleOrDefaultAsync()
                ?? throw new EntityNotFoundException("WorkingHours", $"Working hours with id {id} were not found for barber {barberId}.");
        }

        private async Task EnsureBarberExistsAsync(Guid barberId)
        {
            if (!await _context.Barbers.AnyAsync(b => b.Id == barberId && !b.IsDeleted))
                throw new EntityNotFoundException("Barber", $"Barber with id {barberId} was not found.");
        }


        private async Task ValidateAsync(Guid barberId, WorkingHoursUpsertDTO dto, Guid? excludeId)
         {
             if (dto.EndTime <= dto.StartTime)
                 throw new InvalidArgumentException("WorkingHours", "EndTime must be later than StartTime.");
 
             if (!IsOnSlotGrid(dto.StartTime!.Value) || !IsOnSlotGrid(dto.EndTime!.Value))
                 throw new InvalidArgumentException("WorkingHours", $"StartTime and EndTime must be on a {BookingOptions.SlotMinutes}-minute grid (e.g. 09:00, 09:15).");

             var shopHours = await _context.ShopHours
                             .AsNoTracking()
                             .SingleOrDefaultAsync(s => s.DayOfWeek == dto.DayOfWeek);
             if (shopHours is null)
                 throw new InvalidArgumentException("WorkingHours", $"The barber shop is closed on {dto.DayOfWeek}.");
             if (dto.StartTime < shopHours.OpenTime || dto.EndTime > shopHours.CloseTime)
                throw new InvalidArgumentException("WorkingHours", $"Working hours must be within shop hours ({shopHours.OpenTime:HH\\:mm}–{shopHours.CloseTime:HH\\:mm}).");

            if (await _context.WorkingHours.AnyAsync(w => w.BarberId == barberId && w.DayOfWeek == dto.DayOfWeek && (excludeId == null || w.Id != excludeId)))
                 throw new EntityAlreadyExistsException("WorkingHoursDay", $"The barber already has working hours on {dto.DayOfWeek}.");
         }
    }
}
