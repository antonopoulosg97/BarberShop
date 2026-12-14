using AutoMapper;
using BarberShop.Configuration;
using BarberShop.Data;
using BarberShop.DTO;
using BarberShop.Enums;
using BarberShop.Exceptions;
using BarberShop.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace BarberShop.Services
{
    public class AppointmentService : IAppointmentService
    {
        private readonly IMapper _mapper;
        private readonly BarberContext _context;
        private readonly IAvailabilityService _availabilityService;
        private readonly TimeProvider _timeProvider;
        private readonly IEmailService _emailService;

        public AppointmentService(IMapper mapper, BarberContext context, IAvailabilityService availabilityService, TimeProvider timeProvider, IEmailService emailService)
        {
            _mapper = mapper;
            _context = context;
            _availabilityService = availabilityService;
            _timeProvider = timeProvider;
            _emailService = emailService;
        }

        public async Task<AppointmentReadDTO> CancelAsync(Guid id)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Slots)
                .Include(a => a.Barber)
                .Include(a => a.Customer)
                .Include(a => a.Treatment)
                .Where(a => a.Id == id)
                .SingleOrDefaultAsync()
                    ?? throw new EntityNotFoundException("Appointment", $"Appointment with id {id} was not found.");

            if (appointment.Status != AppointmentStatus.Booked)
                throw new ConflictException("AppointmentStatus", $"Only booked appointments can be cancelled. Current status: {appointment.Status}.");

            var athens = TimeZoneInfo.FindSystemTimeZoneById("Europe/Athens");
            var greekNow = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), athens).DateTime;

            if (appointment.Start <= greekNow)
                throw new ConflictException("AppointmentTime", "Appointments that have already started cannot be cancelled.");

            appointment.Status = AppointmentStatus.Cancelled;
            _context.Slots.RemoveRange(appointment.Slots);
            await _context.SaveChangesAsync();

            await SendCancellationEmailAsync(appointment);

            return _mapper.Map<AppointmentReadDTO>(appointment);
        }

        public async Task<AppointmentReadDTO> CompleteAsync(Guid id)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Barber)
                .Include(a => a.Customer)
                .Include(a => a.Treatment)
                .Where(a => a.Id == id)
                .SingleOrDefaultAsync()
                    ?? throw new EntityNotFoundException("Appointment", $"Appointment with id {id} was not found.");

            if (appointment.Status != AppointmentStatus.Booked)
                throw new ConflictException("AppointmentStatus", $"Only booked appointments can be completed. Current status: {appointment.Status}.");

            var athens = TimeZoneInfo.FindSystemTimeZoneById("Europe/Athens");
            var greekNow = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), athens).DateTime;

            if (appointment.Start >= greekNow)
                throw new ConflictException("AppointmentTime", "Appointments that haven't started cannot be completed.");

            appointment.Status = AppointmentStatus.Completed;
            await _context.SaveChangesAsync();

            return _mapper.Map<AppointmentReadDTO>(appointment);
        }

        public async Task<AppointmentReadDTO> CreateAsync(AppointmentCreateDTO dto)
        {
            await EnsureCustomerExistsAsync(dto.CustomerId);

            var availableStarts = await _availabilityService.GetAvailableSlotsAsync(dto.BarberId, DateOnly.FromDateTime(dto.Start), dto.TreatmentId);

            if (!availableStarts.Contains(dto.Start))
                throw new ConflictException("Slot", $"The time {dto.Start:dd-MM-yyyy} is not available.");

            var durationMin = await _context.Treatments
                .Where(t => t.Id == dto.TreatmentId)
                .Select(t => t.DurationMin)
                .SingleAsync();

            var appointment = _mapper.Map<Appointment>(dto);
            appointment.End = dto.Start.AddMinutes(durationMin);

            if (await _context.Appointments
                .AnyAsync(a => a.CustomerId == dto.CustomerId && a.Status == AppointmentStatus.Booked && a.Start < appointment.End && a.End > dto.Start))
                throw new ConflictException("Customer", $"The customer already has an appointment that overlaps {dto.Start:dd-MM-yyyy}.");

            var slotsNeeded = durationMin / BookingOptions.SlotMinutes;

            for (int i = 0; i < slotsNeeded; i++)
            {
                appointment.Slots.Add(new Slot
                {
                    Start = dto.Start.AddMinutes(i * BookingOptions.SlotMinutes),
                    BarberId = dto.BarberId
                });
            }

            _context.Appointments.Add(appointment);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601})
            {
                throw new ConflictException("Slot", $"The time {dto.Start:dd-MM-yyyy} is no longer available.");
            }

            await _context.Entry(appointment).Reference(a => a.Barber).LoadAsync();
            await _context.Entry(appointment).Reference(a => a.Customer).LoadAsync();
            await _context.Entry(appointment).Reference(a => a.Treatment).LoadAsync();

            await SendConfirmationEmailAsync(appointment);

            return _mapper.Map<AppointmentReadDTO>(appointment);
        }

        public async Task<List<AppointmentReadDTO>> GetByBarberAndDateAsync(Guid barberId, DateOnly date)
        {
            await EnsureBarberExistsAsync(barberId);

            var dayStart = date.ToDateTime(TimeOnly.MinValue);
            var dayEnd = dayStart.AddDays(1);

            var appointments = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Barber)
                .Include(a => a.Customer)
                .Include(a => a.Treatment)
                .Where(a => a.BarberId == barberId && a.Start >= dayStart && a.Start < dayEnd)
                .OrderBy(a => a.Start)
                .ToListAsync();

            return _mapper.Map<List<AppointmentReadDTO>>(appointments);
        }

        public async Task<List<AppointmentReadDTO>> GetByDateAsync(DateOnly date)
        {
            var dayStart = date.ToDateTime(TimeOnly.MinValue);
            var dayEnd = dayStart.AddDays(1);

            var appointments = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Barber)
                .Include(a => a.Customer)
                .Include(a => a.Treatment)
                .Where(a => a.Start >= dayStart && a.Start < dayEnd)
                .OrderBy(a => a.Start)
                    .ThenBy(a => a.BarberId)
                .ToListAsync();

            return _mapper.Map<List<AppointmentReadDTO>>(appointments);
        }

        public async Task<AppointmentReadDTO> GetByIdAsync(Guid id)
        {
            var appointment = await _context.Appointments
                .AsNoTracking()
                .Include(a => a.Barber)
                .Include(a => a.Customer)
                .Include(a => a.Treatment)
                .Where(a => a.Id == id)
                .SingleOrDefaultAsync() ?? throw new EntityNotFoundException("Appointment", $"Appointment with id {id} was not found.");

            return _mapper.Map<AppointmentReadDTO>(appointment);
        }

        private async Task EnsureCustomerExistsAsync(Guid customerId)
        {
            if (!await _context.Customers.AnyAsync(c => c.Id == customerId && !c.IsDeleted))
                throw new EntityNotFoundException("Customer", $"Customer with id {customerId} was not found.");
        }

        private async Task EnsureBarberExistsAsync(Guid barberId)
        {
            if (!await _context.Barbers.AnyAsync(b => b.Id == barberId && !b.IsDeleted))
                throw new EntityNotFoundException("Barber", $"Barber with id {barberId} was not found.");
        }


        private async Task SendConfirmationEmailAsync(Appointment appointment)
        {
            var body = $"""
                Hello {appointment.Customer.Firstname},

                Your appointment has been confirmed.

                Treatment: {appointment.Treatment.Name}
                Barber: {appointment.Barber.Firstname} {appointment.Barber.Lastname}
                Date: {appointment.Start.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}
                Time: {appointment.Start.ToString("HH:mm", CultureInfo.InvariantCulture)}

                Thank you,
                BarberShop
                """;

            await _emailService.SendAsync(
                appointment.Customer.Email,
                $"{appointment.Customer.Firstname} {appointment.Customer.Lastname}",
                "Appointment confirmation",
                body);
        }

        private async Task SendCancellationEmailAsync(Appointment appointment)
        {
            var body = $"""
                Hello {appointment.Customer.Firstname},

                Your appointment has been cancelled.

                Treatment: {appointment.Treatment.Name}
                Barber: {appointment.Barber.Firstname} {appointment.Barber.Lastname}
                Date: {appointment.Start.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}
                Time: {appointment.Start.ToString("HH:mm", CultureInfo.InvariantCulture)}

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
