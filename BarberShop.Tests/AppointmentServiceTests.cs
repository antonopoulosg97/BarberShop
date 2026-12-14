using BarberShop.Configuration;
using BarberShop.Data;
using BarberShop.DTO;
using BarberShop.Enums;
using BarberShop.Exceptions;
using BarberShop.Models;
using BarberShop.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using static BarberShop.Tests.TestSupport;

namespace BarberShop.Tests
{
    public class AppointmentServiceTests : IDisposable
    {
        // "Now" for every test: Monday 14/12/2026 10:00 Greek time (UTC+2 in winter).
        private static readonly DateTimeOffset Now = new(2026, 12, 14, 8, 0, 0, TimeSpan.Zero);
        private static readonly DateOnly Monday = new(2026, 12, 14);
        private static readonly DateOnly Tuesday = new(2026, 12, 15);

        private readonly BarberContext _context;
        private readonly FakeEmailService _emails = new();
        private readonly AppointmentService _service;
        private readonly Treatment _haircut;
        private readonly Barber _nikos;
        private readonly Customer _maria;

        public AppointmentServiceTests()
        {
            _context = CreateContext();

            _haircut = new Treatment { Name = "Haircut", Price = 10m, DurationMin = 30 };
            _nikos = AddBarber("Nikos", "Papadopoulos");
            _maria = AddCustomer("Maria", "maria@test.gr");

            var clock = new FixedTimeProvider(Now);
            var options = Options.Create(new BookingOptions { MaxDaysAhead = 14, MinMinutesAhead = 30 });
            var availability = new AvailabilityService(_context, new HolidayService(_context), options, clock);
            _service = new AppointmentService(CreateMapper(), _context, availability, clock, _emails);
        }

        public void Dispose() => _context.Dispose();

        // ---- CreateAsync ----

        [Fact]
        public async Task CreateAsync_FreeSlot_SavesBookedAppointmentWithSlots()
        {
            var result = await _service.CreateAsync(Booking(_maria, _nikos, At(Tuesday, "10:00")));

            Assert.Equal(AppointmentStatus.Booked, result.Status);
            Assert.Equal(At(Tuesday, "10:30"), result.End);
            Assert.Equal("Nikos", result.BarberFirstname);
            Assert.Equal("Haircut", result.TreatmentName);

            var slotStarts = await _context.Slots
                .Where(s => s.AppointmentId == result.Id)
                .OrderBy(s => s.Start)
                .Select(s => s.Start)
                .ToListAsync();
            Assert.Equal(new[] { At(Tuesday, "10:00"), At(Tuesday, "10:15") }, slotStarts);
        }

        [Fact]
        public async Task CreateAsync_FreeSlot_SendsConfirmationEmail()
        {
            await _service.CreateAsync(Booking(_maria, _nikos, At(Tuesday, "10:00")));

            var email = Assert.Single(_emails.Sent);
            Assert.Equal("maria@test.gr", email.To);
            Assert.Equal("Appointment confirmation", email.Subject);
            Assert.Contains("10:00", email.Body);
        }

        [Fact]
        public async Task CreateAsync_UnknownCustomer_ThrowsNotFound()
        {
            var dto = Booking(_maria, _nikos, At(Tuesday, "10:00")) with { CustomerId = Guid.NewGuid() };

            await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.CreateAsync(dto));
            Assert.Empty(_emails.Sent);
        }

        [Fact]
        public async Task CreateAsync_TimeAlreadyBooked_ThrowsConflict()
        {
            var eleni = AddCustomer("Eleni", "eleni@test.gr");
            await _service.CreateAsync(Booking(_maria, _nikos, At(Tuesday, "10:00")));

            await Assert.ThrowsAsync<ConflictException>(
                () => _service.CreateAsync(Booking(eleni, _nikos, At(Tuesday, "10:00"))));
        }

        [Fact]
        public async Task CreateAsync_CustomerHasOverlappingAppointment_ThrowsConflict()
        {
            var giorgos = AddBarber("Giorgos", "Alexiou");
            await _service.CreateAsync(Booking(_maria, _nikos, At(Tuesday, "10:00")));

            // Same customer, another barber, 10:15 overlaps 10:00–10:30.
            await Assert.ThrowsAsync<ConflictException>(
                () => _service.CreateAsync(Booking(_maria, giorgos, At(Tuesday, "10:15"))));
        }

        [Fact]
        public async Task CreateAsync_BackToBackForSameCustomer_IsAllowed()
        {
            var giorgos = AddBarber("Giorgos", "Alexiou");
            await _service.CreateAsync(Booking(_maria, _nikos, At(Tuesday, "10:00")));

            var second = await _service.CreateAsync(Booking(_maria, giorgos, At(Tuesday, "10:30")));

            Assert.Equal(AppointmentStatus.Booked, second.Status);
        }

        // ---- CancelAsync ----

        [Fact]
        public async Task CancelAsync_FutureBooked_CancelsFreesSlotsAndSendsEmail()
        {
            var booked = await _service.CreateAsync(Booking(_maria, _nikos, At(Tuesday, "10:00")));
            _emails.Sent.Clear();

            var result = await _service.CancelAsync(booked.Id);

            Assert.Equal(AppointmentStatus.Cancelled, result.Status);
            Assert.Equal(At(Tuesday, "10:00"), result.Start); // the appointment keeps its time
            Assert.False(await _context.Slots.AnyAsync(s => s.AppointmentId == booked.Id));
            var email = Assert.Single(_emails.Sent);
            Assert.Equal("Appointment cancelled", email.Subject);
        }

        [Fact]
        public async Task CancelAsync_AlreadyCancelled_ThrowsConflict()
        {
            var booked = await _service.CreateAsync(Booking(_maria, _nikos, At(Tuesday, "10:00")));
            await _service.CancelAsync(booked.Id);

            await Assert.ThrowsAsync<ConflictException>(() => _service.CancelAsync(booked.Id));
        }

        [Fact]
        public async Task CancelAsync_AlreadyStarted_ThrowsConflict()
        {
            var started = AddAppointment(_context, _nikos, _maria, _haircut, At(Monday, "09:30")); // now is 10:00

            await Assert.ThrowsAsync<ConflictException>(() => _service.CancelAsync(started.Id));
        }

        [Fact]
        public async Task CancelAsync_UnknownId_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.CancelAsync(Guid.NewGuid()));
        }

        // ---- CompleteAsync ----

        [Fact]
        public async Task CompleteAsync_StartedAppointment_CompletesAndKeepsSlots()
        {
            var started = AddAppointment(_context, _nikos, _maria, _haircut, At(Monday, "09:30"));

            var result = await _service.CompleteAsync(started.Id);

            Assert.Equal(AppointmentStatus.Completed, result.Status);
            Assert.Equal(2, await _context.Slots.CountAsync(s => s.AppointmentId == started.Id));
        }

        [Fact]
        public async Task CompleteAsync_NotStarted_ThrowsConflict()
        {
            var booked = await _service.CreateAsync(Booking(_maria, _nikos, At(Tuesday, "10:00")));

            await Assert.ThrowsAsync<ConflictException>(() => _service.CompleteAsync(booked.Id));
        }

        // ---- Reads ----

        [Fact]
        public async Task GetByBarberAndDateAsync_ReturnsAllStatusesSortedByStart()
        {
            AddAppointment(_context, _nikos, _maria, _haircut, At(Tuesday, "10:30"));
            AddAppointment(_context, _nikos, _maria, _haircut, At(Tuesday, "09:00"), AppointmentStatus.Cancelled);

            var result = await _service.GetByBarberAndDateAsync(_nikos.Id, Tuesday);

            Assert.Equal(new[] { At(Tuesday, "09:00"), At(Tuesday, "10:30") }, result.Select(a => a.Start));
            Assert.Equal(AppointmentStatus.Cancelled, result[0].Status);
        }

        [Fact]
        public async Task GetByBarberAndDateAsync_UnknownBarber_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(
                () => _service.GetByBarberAndDateAsync(Guid.NewGuid(), Tuesday));
        }

        [Fact]
        public async Task GetByIdAsync_UnknownId_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.GetByIdAsync(Guid.NewGuid()));
        }

        // ---- helpers ----

        // A barber who offers the haircut and works Tuesday 09:00–11:00.
        private Barber AddBarber(string firstname, string lastname)
        {
            var barber = new Barber { Firstname = firstname, Lastname = lastname };
            barber.Treatments.Add(_haircut);
            barber.WorkingHours.Add(new WorkingHours { DayOfWeek = DayOfWeek.Tuesday, StartTime = new TimeOnly(9, 0), EndTime = new TimeOnly(11, 0) });
            _context.Barbers.Add(barber);
            _context.SaveChanges();
            return barber;
        }

        private Customer AddCustomer(string firstname, string email)
        {
            var customer = new Customer { Firstname = firstname, Lastname = "Test", Email = email, PhoneNumber = "6900000000" };
            _context.Customers.Add(customer);
            _context.SaveChanges();
            return customer;
        }

        private AppointmentCreateDTO Booking(Customer customer, Barber barber, DateTime start) => new()
        {
            BarberId = barber.Id,
            CustomerId = customer.Id,
            TreatmentId = _haircut.Id,
            Start = start
        };
    }
}
