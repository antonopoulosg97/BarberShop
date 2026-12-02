using AutoMapper;
using BarberShop.Configuration;
using BarberShop.Data;
using BarberShop.DTO;
using BarberShop.Exceptions;
using BarberShop.Models;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace BarberShop.Services
{
    public class AppointmentService : IAppointmentService
    {
        private readonly IMapper _mapper;
        private readonly BarberContext _context;
        private readonly IAvailabilityService _availabilityService;

        public AppointmentService(IMapper mapper, BarberContext context, IAvailabilityService availabilityService)
        {
            _mapper = mapper;
            _context = context;
            _availabilityService = availabilityService;
        }

        public async Task<AppointmentReadDTO> CreateAsync(AppointmentCreateDTO dto)
        {
            await EnsureCustomerExistsAsync(dto.CustomerId);

            var availableStarts = await _availabilityService.GetAvailableSlotsAsync(dto.BarberId, DateOnly.FromDateTime(dto.Start), dto.TreatmentId);

            if (!availableStarts.Contains(dto.Start))
                throw new ConflictException("Slot", $"The time {dto.Start:yyyy-MM-dd HH:mm} is not available.");

            var durationMin = await _context.Treatments
                .Where(t => t.Id == dto.TreatmentId)
                .Select(t => t.DurationMin)
                .SingleAsync();

            var appointment = _mapper.Map<Appointment>(dto);
            appointment.End = dto.Start.AddMinutes(durationMin);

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
                throw new ConflictException("Slot", $"The time {dto.Start:yyyy-MM-dd HH:mm} is no longer available.");
            }


            return _mapper.Map<AppointmentReadDTO>(appointment);

        }

        public async Task<AppointmentReadDTO> GetByIdAsync(Guid id)
        {
            var appointment = await _context.Appointments
                .AsNoTracking()
                .Where(a => a.Id == id)
                .SingleOrDefaultAsync() ?? throw new EntityNotFoundException("Appointment", $"Appointment with id {id} was not found.");

            return _mapper.Map<AppointmentReadDTO>(appointment);
        }

        private async Task EnsureCustomerExistsAsync(Guid customerId)
        {
            if (!await _context.Customers.AnyAsync(c => c.Id == customerId && !c.IsDeleted))
                throw new EntityNotFoundException("Customer", $"Customer with id {customerId} was not found.");
        }

    }
}
