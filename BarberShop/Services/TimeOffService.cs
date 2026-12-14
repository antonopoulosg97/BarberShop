using AutoMapper;
using BarberShop.Data;
using BarberShop.DTO;
using BarberShop.Enums;
using BarberShop.Exceptions;
using BarberShop.Models;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace BarberShop.Services
{
    public class TimeOffService : ITimeOffService
    {

        private readonly IMapper _mapper;
        private readonly BarberContext _context;
        private readonly IEmailService _emailService;
        private readonly TimeProvider _timeProvider;

        public TimeOffService(IMapper mapper, BarberContext context, IEmailService emailService, TimeProvider timeProvider)
        {
            _mapper = mapper;
            _context = context;
            _emailService = emailService;
            _timeProvider = timeProvider;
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
                    .Include(a => a.Customer)
                    .Include(a => a.Barber)
                    .Include(a => a.Treatment)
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

            var athens = TimeZoneInfo.FindSystemTimeZoneById("Europe/Athens");
            var greekNow = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), athens).DateTime;

            foreach (var appointment in appointments.Where(a => a.Start > greekNow))
            {
                await SendTimeOffCancellationEmailAsync(appointment);
            }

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

        private async Task SendTimeOffCancellationEmailAsync(Appointment appointment)
        {
            var body = $"""
                Hello {appointment.Customer.Firstname},

                Unfortunately, your appointment has been cancelled because the barber is unavailable that day.
                You are welcome to book a new appointment for another day or with another barber.

                Treatment: {appointment.Treatment.Name}
                Barber: {appointment.Barber.Firstname} {appointment.Barber.Lastname}
                Date: {appointment.Start.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}
                Time: {appointment.Start.ToString("HH:mm", CultureInfo.InvariantCulture)}

                We apologise for the inconvenience.
                BarberShop
                """;

            await _emailService.SendAsync(
                appointment.Customer.Email,
                $"{appointment.Customer.Firstname} {appointment.Customer.Lastname}",
                "Appointment cancelled",
                body);
        }
    }
}
