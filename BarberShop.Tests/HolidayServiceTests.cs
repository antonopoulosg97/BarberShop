using BarberShop.Data;
using BarberShop.Services;
using Microsoft.EntityFrameworkCore;

namespace BarberShop.Tests
{
    public class HolidayServiceTests
    {
        // These tests only call methods (or paths) that don't use the database,
        // so no BarberContext is needed.
        private readonly HolidayService _service = new HolidayService(null!);

        [Theory]
        [InlineData(2024, 5, 5)]
        [InlineData(2025, 4, 20)]
        [InlineData(2026, 4, 12)]
        [InlineData(2027, 5, 2)]
        public void GetOrthodoxEaster_ReturnsCorrectDate(int year, int month, int day)
        {
            var easter = _service.GetOrthodoxEaster(year);

            Assert.Equal(new DateOnly(year, month, day), easter);
        }

        [Fact]
        public void GetMovableHolidays_2026_ReturnsCorrectDatesAndNames()
        {
            var expected = new List<(DateOnly Date, string Name)>
            {
                (new DateOnly(2026, 2, 23), "Καθαρά Δευτέρα"),
                (new DateOnly(2026, 4, 10), "Μεγάλη Παρασκευή"),
                (new DateOnly(2026, 4, 12), "Κυριακή του Πάσχα"),
                (new DateOnly(2026, 4, 13), "Δευτέρα του Πάσχα"),
                (new DateOnly(2026, 6, 1), "Αγίου Πνεύματος")
            };

            var holidays = _service.GetMovableHolidays(2026);

            Assert.Equal(expected, holidays);
        }

        // Only movable holidays: they return true before the database is reached.
        [Theory]
        [InlineData(2026, 2, 23)]
        [InlineData(2026, 4, 10)]
        [InlineData(2026, 4, 12)]
        [InlineData(2026, 4, 13)]
        [InlineData(2026, 6, 1)]
        public async Task IsHolidayAsync_MovableHoliday_ReturnsTrue(int year, int month, int day)
        {
            var isHoliday = await _service.IsHolidayAsync(new DateOnly(year, month, day));

            Assert.True(isHoliday);
        }

        // Fixed holidays come from the seed data (HasData), so these tests need a database.
        [Theory]
        [InlineData(2026, 1, 1)]
        [InlineData(2026, 3, 25)]
        [InlineData(2026, 12, 25)]
        [InlineData(2027, 10, 28)]
        public async Task IsHolidayAsync_FixedHoliday_ReturnsTrue(int year, int month, int day)
        {
            using var context = CreateContext();
            var service = new HolidayService(context);

            var isHoliday = await service.IsHolidayAsync(new DateOnly(year, month, day));

            Assert.True(isHoliday);
        }

        [Theory]
        [InlineData(2026, 3, 15)]
        [InlineData(2026, 4, 11)] // Μεγάλο Σάββατο: not a holiday (user's decision)
        [InlineData(2026, 7, 1)]
        public async Task IsHolidayAsync_NormalDay_ReturnsFalse(int year, int month, int day)
        {
            using var context = CreateContext();
            var service = new HolidayService(context);

            var isHoliday = await service.IsHolidayAsync(new DateOnly(year, month, day));

            Assert.False(isHoliday);
        }

        // A new in-memory database per test (unique name), with the seed data applied.
        private static BarberContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<BarberContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            var context = new BarberContext(options);
            context.Database.EnsureCreated();
            return context;
        }
    }
}
