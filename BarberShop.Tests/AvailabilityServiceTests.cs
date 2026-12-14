using BarberShop.Configuration;
using BarberShop.Data;
using BarberShop.Exceptions;
using BarberShop.Models;
using BarberShop.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using static BarberShop.Tests.TestSupport;

namespace BarberShop.Tests
{
    public class AvailabilityServiceTests : IDisposable
    {
        // "Now" for every test: Monday 14/12/2026 10:00 Greek time (UTC+2 in winter).
        private static readonly DateTimeOffset Now = new(2026, 12, 14, 8, 0, 0, TimeSpan.Zero);
        private static readonly DateOnly Monday = new(2026, 12, 14);
        private static readonly DateOnly Tuesday = new(2026, 12, 15);

        private readonly BarberContext _context;
        private readonly AvailabilityService _service;
        private readonly Barber _barber;
        private readonly Treatment _haircut;

        // xUnit creates a new instance for every test, so every test gets its own fresh data.
        public AvailabilityServiceTests()
        {
            _context = CreateContext();

            _haircut = new Treatment { Name = "Haircut", Price = 10m, DurationMin = 30 };
            _barber = new Barber { Firstname = "Nikos", Lastname = "Papadopoulos" };
            _barber.Treatments.Add(_haircut);
            _barber.WorkingHours.Add(new WorkingHours
            {
                DayOfWeek = DayOfWeek.Tuesday,
                StartTime = new TimeOnly(9, 0),
                EndTime = new TimeOnly(11, 0)
            });
            _context.Barbers.Add(_barber);
            _context.SaveChanges();

            var options = Options.Create(new BookingOptions { MaxDaysAhead = 14, MinMinutesAhead = 30 });
            _service = new AvailabilityService(_context, new HolidayService(_context), options, new FixedTimeProvider(Now));
        }

        public void Dispose() => _context.Dispose();

        [Fact]
        public async Task GetAvailableSlotsAsync_NoBookings_ReturnsEveryStartWithinWorkingHours()
        {
            var slots = await _service.GetAvailableSlotsAsync(_barber.Id, Tuesday, _haircut.Id);

            // 30' treatment, 09:00–11:00: the last start that still fits is 10:30.
            Assert.Equal(Times(Tuesday, "09:00", "09:15", "09:30", "09:45", "10:00", "10:15", "10:30"), slots);
        }

        [Fact]
        public async Task GetAvailableSlotsAsync_OccupiedSlot_ExcludesStartsThatOverlapIt()
        {
            AddBooking(At(Tuesday, "10:00"), slots: 1); // 10:00–10:15 is taken

            var slots = await _service.GetAvailableSlotsAsync(_barber.Id, Tuesday, _haircut.Id);

            // 09:45 (needs 09:45 + 10:00) and 10:00 overlap the booking; back-to-back is fine.
            Assert.Equal(Times(Tuesday, "09:00", "09:15", "09:30", "10:15", "10:30"), slots);
        }

        [Fact]
        public async Task GetAvailableSlotsAsync_Today_SkipsStartsBeforeMinMinutesAhead()
        {
            AddWorkingHours(DayOfWeek.Monday, "09:00", "12:00");

            var slots = await _service.GetAvailableSlotsAsync(_barber.Id, Monday, _haircut.Id);

            // Now is 10:00 and MinMinutesAhead is 30, so the first start is 10:30.
            Assert.Equal(Times(Monday, "10:30", "10:45", "11:00", "11:15", "11:30"), slots);
        }

        [Fact]
        public async Task GetAvailableSlotsAsync_FixedHoliday_ReturnsEmpty()
        {
            AddWorkingHours(DayOfWeek.Friday, "09:00", "17:00");

            var slots = await _service.GetAvailableSlotsAsync(_barber.Id, new DateOnly(2026, 12, 25), _haircut.Id);

            Assert.Empty(slots);
        }

        [Fact]
        public async Task GetAvailableSlotsAsync_TimeOff_ReturnsEmpty()
        {
            AddTimeOff(Tuesday, Tuesday, isDeleted: false);

            var slots = await _service.GetAvailableSlotsAsync(_barber.Id, Tuesday, _haircut.Id);

            Assert.Empty(slots);
        }

        [Fact]
        public async Task GetAvailableSlotsAsync_DeletedTimeOff_DoesNotBlock()
        {
            AddTimeOff(Tuesday, Tuesday, isDeleted: true);

            var slots = await _service.GetAvailableSlotsAsync(_barber.Id, Tuesday, _haircut.Id);

            Assert.Equal(7, slots.Count);
        }

        [Fact]
        public async Task GetAvailableSlotsAsync_NoWorkingHours_ReturnsEmpty()
        {
            var wednesday = new DateOnly(2026, 12, 16);

            var slots = await _service.GetAvailableSlotsAsync(_barber.Id, wednesday, _haircut.Id);

            Assert.Empty(slots);
        }

        [Fact]
        public async Task GetAvailableSlotsAsync_DateInPast_Throws()
        {
            var yesterday = new DateOnly(2026, 12, 13);

            await Assert.ThrowsAsync<InvalidArgumentException>(
                () => _service.GetAvailableSlotsAsync(_barber.Id, yesterday, _haircut.Id));
        }

        [Fact]
        public async Task GetAvailableSlotsAsync_DateAfterMaxDaysAhead_Throws()
        {
            var tooFar = Monday.AddDays(15);

            await Assert.ThrowsAsync<InvalidArgumentException>(
                () => _service.GetAvailableSlotsAsync(_barber.Id, tooFar, _haircut.Id));
        }

        [Fact]
        public async Task GetAvailableSlotsAsync_LastDayOfWindow_IsAllowed()
        {
            var lastDay = Monday.AddDays(14); // Monday 28/12, no working hours that day

            var slots = await _service.GetAvailableSlotsAsync(_barber.Id, lastDay, _haircut.Id);

            Assert.Empty(slots); // no exception: the last day is inside the window
        }

        [Fact]
        public async Task GetAvailableSlotsAsync_UnknownBarber_Throws()
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(
                () => _service.GetAvailableSlotsAsync(Guid.NewGuid(), Tuesday, _haircut.Id));
        }

        [Fact]
        public async Task GetAvailableSlotsAsync_DeletedBarber_Throws()
        {
            _barber.IsDeleted = true;
            _context.SaveChanges();

            await Assert.ThrowsAsync<EntityNotFoundException>(
                () => _service.GetAvailableSlotsAsync(_barber.Id, Tuesday, _haircut.Id));
        }

        [Fact]
        public async Task GetAvailableSlotsAsync_UnknownTreatment_Throws()
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(
                () => _service.GetAvailableSlotsAsync(_barber.Id, Tuesday, Guid.NewGuid()));
        }

        [Fact]
        public async Task GetAvailableSlotsAsync_BarberDoesNotOfferTreatment_Throws()
        {
            var shave = new Treatment { Name = "Shave", Price = 8m, DurationMin = 15 };
            _context.Treatments.Add(shave);
            _context.SaveChanges();

            await Assert.ThrowsAsync<InvalidArgumentException>(
                () => _service.GetAvailableSlotsAsync(_barber.Id, Tuesday, shave.Id));
        }

        // ---- helpers ----

        private void AddWorkingHours(DayOfWeek day, string start, string end)
        {
            _context.WorkingHours.Add(new WorkingHours
            {
                BarberId = _barber.Id,
                DayOfWeek = day,
                StartTime = TimeOnly.Parse(start),
                EndTime = TimeOnly.Parse(end)
            });
            _context.SaveChanges();
        }

        private void AddTimeOff(DateOnly start, DateOnly end, bool isDeleted)
        {
            _context.TimeOffs.Add(new TimeOff { BarberId = _barber.Id, StartDate = start, EndDate = end, IsDeleted = isDeleted });
            _context.SaveChanges();
        }

        // A booked appointment that occupies `slots` consecutive 15' slots from `start`.
        private void AddBooking(DateTime start, int slots)
        {
            var customer = new Customer { Firstname = "Maria", Lastname = "K", Email = "maria@test.gr", PhoneNumber = "6900000000" };
            var appointment = new Appointment
            {
                Barber = _barber,
                Customer = customer,
                Treatment = _haircut,
                Start = start,
                End = start.AddMinutes(slots * BookingOptions.SlotMinutes)
            };
            for (int i = 0; i < slots; i++)
                appointment.Slots.Add(new Slot { BarberId = _barber.Id, Start = start.AddMinutes(i * BookingOptions.SlotMinutes) });

            _context.Appointments.Add(appointment);
            _context.SaveChanges();
        }

        private static List<DateTime> Times(DateOnly date, params string[] times) => times.Select(t => At(date, t)).ToList();
    }
}
