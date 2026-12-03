using AutoMapper;
using BarberShop.Data;
using BarberShop.DTO;
using BarberShop.Enums;
using BarberShop.Exceptions;
using BarberShop.Models;
using Microsoft.EntityFrameworkCore;

namespace BarberShop.Services
{
    public class TimeOffService : ITimeOffService
    {

        private readonly IMapper _mapper;
        private readonly BarberContext _context;

        public TimeOffService(IMapper mapper, BarberContext context)
        {
            _mapper = mapper;
            _context = context;
        }
        public async Task<TimeOffReadDTO> CreateAsync(Guid barberId, TimeOffCreateDTO dto)
        {
            await EnsureBarberExistsAsync(barberId);

            if (dto.EndDate < dto.StartDate)
                throw new InvalidArgumentException("TimeOff", $"The end date {dto.EndDate:dd-MM-yyyy} is earlier than the start date {dto.StartDate:dd-MM-yyyy}.");
            if (dto.StartDate.Year != dto.EndDate.Year) 
                throw new InvalidArgumentException("TimeOff", "The start date and end date must be in the same year");
            if (await _context.TimeOffs.AnyAsync(t => !t.IsDeleted && t.BarberId == barberId
                    && t.StartDate <= dto.EndDate && t.EndDate >= dto.StartDate))
                throw new ConflictException("TimeOff", "The time off overlaps an existing time off of this barber.");

            var rangeStart = dto.StartDate.ToDateTime(TimeOnly.MinValue);
            var rangeEnd = dto.EndDate.AddDays(1).ToDateTime(TimeOnly.MinValue);

            var appointments = await _context.Appointments
                    .Include(a => a.Slots)
                    .Where(a => a.BarberId == barberId
                    && a.Status == AppointmentStatus.Booked
                    && a.Start >= rangeStart && a.Start < rangeEnd )
                    .ToListAsync();
            foreach (var appointment in appointments)
            {
                appointment.Status = AppointmentStatus.Cancelled;
                _context.Slots.RemoveRange(appointment.Slots);
            }

            var timeOff = _mapper.Map<TimeOff>(dto);
            timeOff.BarberId = barberId;
            
            

            _context.TimeOffs.Add(timeOff);
            await _context.SaveChangesAsync();

            await _context.Entry(timeOff).Reference(t => t.Barber).LoadAsync();

            return _mapper.Map<TimeOffReadDTO>(timeOff);
            
        }

        public async Task DeleteAsync(Guid barberId, Guid id)
        {
            await EnsureBarberExistsAsync(barberId);

            var timeOff = await _context.TimeOffs
                                    .Where(t => t.Id == id && !t.IsDeleted && t.BarberId == barberId)
                                    .SingleOrDefaultAsync()
                                    ?? throw new EntityNotFoundException("TimeOff", $"Time off with id {id} was not found.");
            _context.TimeOffs.Remove(timeOff);
            await _context.SaveChangesAsync();
        }

        public async Task<List<TimeOffReadDTO>> GetAllAsync(int year, TimeOffSortBy? sortBy)
        {
            var query = _context.TimeOffs
                .AsNoTracking()
                .Include(t => t.Barber)
                .Where(t => !t.IsDeleted && t.StartDate >= new DateOnly(year, 01, 01) && t.StartDate <= new DateOnly (year, 12, 31));

            var ordered = (sortBy ?? TimeOffSortBy.StartDate) switch
            {
                TimeOffSortBy.EndDate => query.OrderBy(t => t.EndDate),
                TimeOffSortBy.Lastname => query.OrderBy(t => t.Barber.Lastname),
                _ => query.OrderBy(t => t.StartDate)
            };

            var timeOffs = await ordered
                .ThenBy(t => t.Id)
                .ToListAsync();

            return _mapper.Map<List<TimeOffReadDTO>>(timeOffs);
        }

        public async Task<List<TimeOffReadDTO>> GetByBarberAsync(Guid barberId)
        {
            await EnsureBarberExistsAsync(barberId);

            var timeOffs = await _context.TimeOffs
                .AsNoTracking()
                .Include(t => t.Barber)
                .Where(t => !t.IsDeleted && t.BarberId == barberId)
                .OrderBy(t => t.StartDate)
                .ToListAsync();

            return _mapper.Map<List<TimeOffReadDTO>>(timeOffs);
        }

        public async Task<TimeOffReadDTO> GetByIdAsync(Guid barberId, Guid id)
        {
            await EnsureBarberExistsAsync(barberId);

            var timeOff = await _context.TimeOffs
                .AsNoTracking()
                .Include(t => t.Barber)
                .Where(t => t.Id == id && !t.IsDeleted && t.BarberId == barberId)
                .SingleOrDefaultAsync() ?? throw new EntityNotFoundException("TimeOff", $"Time off with id {id} was not found.");

            return _mapper.Map<TimeOffReadDTO>(timeOff); 
        }

        private async Task EnsureBarberExistsAsync(Guid barberId)
        {
            if (!await _context.Barbers.AnyAsync(b => b.Id == barberId && !b.IsDeleted))
                throw new EntityNotFoundException("Barber", $"Barber with id {barberId} was not found.");
        }
    }
}
