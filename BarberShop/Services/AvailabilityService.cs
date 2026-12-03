using BarberShop.Configuration;
using BarberShop.Data;
using BarberShop.Exceptions;
using BarberShop.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;


namespace BarberShop.Services
{
    public class AvailabilityService : IAvailabilityService
    {
        private readonly BarberContext _context;
        private readonly IHolidayService _holidayService;
        private readonly BookingOptions _bookingOptions;
        private readonly TimeProvider _timeProvider;

        public AvailabilityService(BarberContext context, IHolidayService holidayService,
             IOptions<BookingOptions> bookingOptions, TimeProvider timeProvider)
         {
             _context = context;
             _holidayService = holidayService;
             _bookingOptions = bookingOptions.Value;
             _timeProvider = timeProvider;
         }

        public async Task<List<DateTime>> GetAvailableSlotsAsync(Guid barberId, DateOnly date, Guid treatmentId)
        {
            await EnsureBarberExistsAsync(barberId);
            var treatment = await GetTreatmentAsync(treatmentId);
            await EnsureBarberOffersTreatmentAsync(barberId, treatmentId);
            var earliestStart = ValidateBookingWindow(date);

            if (await _holidayService.IsHolidayAsync(date)) return new List<DateTime>();
            if (await _context.TimeOffs.AnyAsync(t => !t.IsDeleted && t.BarberId == barberId && t.StartDate <= date && t.EndDate >= date)) return new List<DateTime>();

            var workingHours = await _context.WorkingHours
                                .AsNoTracking()
                                .Where(w => w.BarberId == barberId && w.DayOfWeek == date.DayOfWeek)
                                .SingleOrDefaultAsync();
            if (workingHours == null) return new List<DateTime>();

            int slotsNeeded = treatment.DurationMin / BookingOptions.SlotMinutes;

            var dayStart = date.ToDateTime(TimeOnly.MinValue);
            var dayEnd = dayStart.AddDays(1);

            var occupiedStarts = await _context.Slots
                                    .Where(s => s.BarberId == barberId && s.Start >= dayStart && s.Start < dayEnd)
                                    .Select(s => s.Start)
                                    .ToHashSetAsync();

            var workStart = date.ToDateTime(workingHours.StartTime);
            var workEnd = date.ToDateTime(workingHours.EndTime);

            var availableStarts = new List<DateTime>();

            for (DateTime candidate = workStart; candidate.AddMinutes(treatment.DurationMin) <= workEnd; candidate = candidate.AddMinutes(BookingOptions.SlotMinutes))
            {
                if (candidate < earliestStart) continue;

                bool allSlotsFree = Enumerable.Range(0, slotsNeeded)
                     .All(i => !occupiedStarts.Contains(candidate.AddMinutes(i * BookingOptions.SlotMinutes)));
                 
                if (allSlotsFree) availableStarts.Add(candidate);
            }

            return availableStarts;

        }

        private async Task EnsureBarberExistsAsync(Guid barberId)
        {
            if (!await _context.Barbers.AnyAsync(b => b.Id == barberId && !b.IsDeleted))
                throw new EntityNotFoundException("Barber", $"Barber with id {barberId} was not found.");
        }

        private async Task<Treatment> GetTreatmentAsync(Guid treatmentId)
        {
            return await _context.Treatments
                .AsNoTracking()
                .Where(t => t.Id == treatmentId && !t.IsDeleted)
                .SingleOrDefaultAsync() ?? throw new EntityNotFoundException("Treatment", $"Treatment with id {treatmentId} was not found.");
        }

        private async Task EnsureBarberOffersTreatmentAsync(Guid barberId, Guid treatmentId)
        {
            if (!await _context.Barbers.AnyAsync(b => b.Id == barberId && b.Treatments.Any(t =>  t.Id == treatmentId)))
                throw new InvalidArgumentException("BarberTreatment", $"Barber with id {barberId} does not offer treatment with id {treatmentId}.");
        }

        private DateTime ValidateBookingWindow(DateOnly date)
        {
            
            var athens = TimeZoneInfo.FindSystemTimeZoneById("Europe/Athens");
            var greekNow = TimeZoneInfo.ConvertTime(_timeProvider.GetUtcNow(), athens);
            var today = DateOnly.FromDateTime(greekNow.DateTime);
            var firstDay = today;
            var lastDay = today.AddDays(_bookingOptions.MaxDaysAhead);

            if (date < firstDay || date > lastDay)
                throw new InvalidArgumentException("Date", $"The booking must be between {firstDay:yyyy-MM-dd} and {lastDay:yyyy-MM-dd}.");

            var earliestBooking = greekNow.AddMinutes(_bookingOptions.MinMinutesAhead);
            return earliestBooking.DateTime;
          
                
        }

    }
}
