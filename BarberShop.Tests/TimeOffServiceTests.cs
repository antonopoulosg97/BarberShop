using BarberShop.Data;
using BarberShop.DTO;
using BarberShop.Enums;
using BarberShop.Exceptions;
using BarberShop.Models;
using BarberShop.Services;
using Microsoft.EntityFrameworkCore;
using static BarberShop.Tests.TestSupport;

namespace BarberShop.Tests
{
    public class TimeOffServiceTests : IDisposable
    {
        // "Now" for every test: Monday 14/12/2026 10:00 Greek time (UTC+2 in winter).
        private static readonly DateTimeOffset Now = new(2026, 12, 14, 8, 0, 0, TimeSpan.Zero);
        private static readonly DateOnly Monday = new(2026, 12, 14);
        private static readonly DateOnly Tuesday = new(2026, 12, 15);
        private static readonly DateOnly Wednesday = new(2026, 12, 16);
        private static readonly DateOnly Friday = new(2026, 12, 18);

        private readonly BarberContext _context;
        private readonly FakeEmailService _emails = new();
        private readonly TimeOffService _service;
        private readonly Treatment _haircut;
        private readonly Barber _nikos;
        private readonly Customer _maria;

        public TimeOffServiceTests()
        {
            _context = CreateContext();

            _haircut = new Treatment { Name = "Haircut", Price = 10m, DurationMin = 30 };
            _nikos = new Barber { Firstname = "Nikos", Lastname = "Papadopoulos" };
            _maria = new Customer { Firstname = "Maria", Lastname = "Test", Email = "maria@test.gr", PhoneNumber = "6900000000" };
            _context.AddRange(_haircut, _nikos, _maria);
            _context.SaveChanges();

            _service = new TimeOffService(CreateMapper(), _context, _emails, new FixedTimeProvider(Now));
        }

        public void Dispose() => _context.Dispose();

        // ---- CreateAsync: validation ----

        [Fact]
        public async Task CreateAsync_ValidDates_SavesTimeOff()
        {
            var result = await _service.CreateAsync(_nikos.Id, Dates(new(2026, 12, 21), new(2026, 12, 23)));

            Assert.Equal("Nikos", result.BarberFirstname);
            Assert.Equal(new DateOnly(2026, 12, 23), result.EndDate);
            Assert.True(await _context.TimeOffs.AnyAsync(t => t.Id == result.Id));
        }

        [Fact]
        public async Task CreateAsync_EndBeforeStart_ThrowsInvalidArgument()
        {
            await Assert.ThrowsAsync<InvalidArgumentException>(
                () => _service.CreateAsync(_nikos.Id, Dates(new(2026, 12, 23), new(2026, 12, 21))));
        }

        [Fact]
        public async Task CreateAsync_DifferentYears_ThrowsInvalidArgument()
        {
            await Assert.ThrowsAsync<InvalidArgumentException>(
                () => _service.CreateAsync(_nikos.Id, Dates(new(2026, 12, 28), new(2027, 1, 2))));
        }

        [Fact]
        public async Task CreateAsync_SharesEndDayWithExisting_ThrowsConflict()
        {
            await _service.CreateAsync(_nikos.Id, Dates(new(2026, 12, 21), new(2026, 12, 23)));

            // The end day counts, so 23/12 is in both.
            await Assert.ThrowsAsync<ConflictException>(
                () => _service.CreateAsync(_nikos.Id, Dates(new(2026, 12, 23), new(2026, 12, 24))));
        }

        [Fact]
        public async Task CreateAsync_OverlapWithDeletedTimeOff_IsAllowed()
        {
            var first = await _service.CreateAsync(_nikos.Id, Dates(new(2026, 12, 21), new(2026, 12, 23)));
            await _service.DeleteAsync(_nikos.Id, first.Id);

            var second = await _service.CreateAsync(_nikos.Id, Dates(new(2026, 12, 21), new(2026, 12, 23)));

            Assert.NotEqual(first.Id, second.Id);
        }

        [Fact]
        public async Task CreateAsync_UnknownBarber_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(
                () => _service.CreateAsync(Guid.NewGuid(), Dates(Tuesday, Tuesday)));
        }

        // ---- CreateAsync: cancelling appointments ----

        [Fact]
        public async Task CreateAsync_CancelsOnlyBookedAppointmentsInRange()
        {
            var bookedInRange = AddAppointment(_context, _nikos, _maria, _haircut, At(Tuesday, "10:00"));
            var completedInRange = AddAppointment(_context, _nikos, _maria, _haircut, At(Wednesday, "10:00"), AppointmentStatus.Completed);
            var bookedOutside = AddAppointment(_context, _nikos, _maria, _haircut, At(Friday, "10:00"));

            await _service.CreateAsync(_nikos.Id, Dates(Tuesday, Wednesday));

            Assert.Equal(AppointmentStatus.Cancelled, bookedInRange.Status);
            Assert.Equal(AppointmentStatus.Completed, completedInRange.Status);
            Assert.Equal(AppointmentStatus.Booked, bookedOutside.Status);
            Assert.False(await _context.Slots.AnyAsync(s => s.AppointmentId == bookedInRange.Id));
            Assert.True(await _context.Slots.AnyAsync(s => s.AppointmentId == bookedOutside.Id));
        }

        [Fact]
        public async Task CreateAsync_EmailsOnlyFutureAppointments()
        {
            var past = AddAppointment(_context, _nikos, _maria, _haircut, At(Monday, "09:00"));    // before now (10:00)
            var future = AddAppointment(_context, _nikos, _maria, _haircut, At(Monday, "11:00"));  // after now

            await _service.CreateAsync(_nikos.Id, Dates(Monday, Monday));

            Assert.Equal(AppointmentStatus.Cancelled, past.Status);
            Assert.Equal(AppointmentStatus.Cancelled, future.Status);
            var email = Assert.Single(_emails.Sent);
            Assert.Equal("maria@test.gr", email.To);
            Assert.Contains("11:00", email.Body);
        }

        // ---- Delete and reads ----

        [Fact]
        public async Task DeleteAsync_SoftDeletesAndHidesIt()
        {
            var created = await _service.CreateAsync(_nikos.Id, Dates(Tuesday, Tuesday));

            await _service.DeleteAsync(_nikos.Id, created.Id);

            Assert.True(_context.TimeOffs.Single(t => t.Id == created.Id).IsDeleted);
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.GetByIdAsync(_nikos.Id, created.Id));
        }

        [Fact]
        public async Task GetByIdAsync_OtherBarbersTimeOff_ThrowsNotFound()
        {
            var giorgos = AddBarber("Giorgos", "Alexiou");
            var created = await _service.CreateAsync(_nikos.Id, Dates(Tuesday, Tuesday));

            await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.GetByIdAsync(giorgos.Id, created.Id));
        }

        [Fact]
        public async Task GetAllAsync_ReturnsOnlyThatYear_SortedByLastname()
        {
            var giorgos = AddBarber("Giorgos", "Alexiou");
            await _service.CreateAsync(_nikos.Id, Dates(new(2026, 12, 21), new(2026, 12, 21)));
            await _service.CreateAsync(giorgos.Id, Dates(new(2026, 12, 28), new(2026, 12, 28)));
            await _service.CreateAsync(_nikos.Id, Dates(new(2027, 1, 5), new(2027, 1, 5)));

            var result = await _service.GetAllAsync(2026, TimeOffSortBy.Lastname);

            Assert.Equal(new[] { "Alexiou", "Papadopoulos" }, result.Select(t => t.BarberLastname));
        }

        // ---- helpers ----

        private Barber AddBarber(string firstname, string lastname)
        {
            var barber = new Barber { Firstname = firstname, Lastname = lastname };
            _context.Barbers.Add(barber);
            _context.SaveChanges();
            return barber;
        }

        private static TimeOffCreateDTO Dates(DateOnly start, DateOnly end) => new() { StartDate = start, EndDate = end };
    }
}
