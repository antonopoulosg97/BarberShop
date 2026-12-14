using AutoMapper;
using BarberShop.Configuration;
using BarberShop.Data;
using BarberShop.Enums;
using BarberShop.Models;
using BarberShop.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BarberShop.Tests
{
    // Shared helpers for the service tests.
    internal static class TestSupport
    {
        // A new in-memory database per call (unique name), with the seed data applied.
        public static BarberContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<BarberContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            var context = new BarberContext(options);
            context.Database.EnsureCreated();
            return context;
        }

        // The same AutoMapper profile as the API (Program.cs).
        public static IMapper CreateMapper()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddAutoMapper(cfg => { }, typeof(MapperConfig));
            return services.BuildServiceProvider().GetRequiredService<IMapper>();
        }

        // Inserts an appointment directly (no availability checks), e.g. one in the past.
        // Booked and Completed appointments hold their slots; Cancelled ones don't.
        public static Appointment AddAppointment(BarberContext context, Barber barber, Customer customer, Treatment treatment,
            DateTime start, AppointmentStatus status = AppointmentStatus.Booked)
        {
            var appointment = new Appointment
            {
                Barber = barber,
                Customer = customer,
                Treatment = treatment,
                Start = start,
                End = start.AddMinutes(treatment.DurationMin),
                Status = status
            };

            if (status != AppointmentStatus.Cancelled)
            {
                for (int i = 0; i < treatment.DurationMin / BookingOptions.SlotMinutes; i++)
                    appointment.Slots.Add(new Slot { BarberId = barber.Id, Start = start.AddMinutes(i * BookingOptions.SlotMinutes) });
            }

            context.Appointments.Add(appointment);
            context.SaveChanges();
            return appointment;
        }

        public static DateTime At(DateOnly date, string time) => date.ToDateTime(TimeOnly.Parse(time));
    }

    // A clock that always returns the same moment, so the tests never depend on the real time.
    internal sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    // Records emails instead of sending them, so tests can check what would have been sent.
    internal sealed class FakeEmailService : IEmailService
    {
        public List<(string To, string Subject, string Body)> Sent { get; } = new();

        public Task SendAsync(string toAddress, string toName, string subject, string body)
        {
            Sent.Add((toAddress, subject, body));
            return Task.CompletedTask;
        }
    }
}
