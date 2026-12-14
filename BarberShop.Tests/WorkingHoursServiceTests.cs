using BarberShop.Data;
using BarberShop.DTO;
using BarberShop.Exceptions;
using BarberShop.Models;
using BarberShop.Services;
using static BarberShop.Tests.TestSupport;

namespace BarberShop.Tests
{
    public class WorkingHoursServiceTests : IDisposable
    {
        private readonly BarberContext _context;
        private readonly WorkingHoursService _service;
        private readonly Barber _nikos;

        public WorkingHoursServiceTests()
        {
            _context = CreateContext(); // seed: Monday closed, Tuesday 08:00–18:00, Saturday 08:00–16:00
            _nikos = new Barber { Firstname = "Nikos", Lastname = "Papadopoulos" };
            _context.Barbers.Add(_nikos);
            _context.SaveChanges();

            _service = new WorkingHoursService(CreateMapper(), _context);
        }

        public void Dispose() => _context.Dispose();

        // ---- CreateAsync ----

        [Fact]
        public async Task CreateAsync_ValidHours_SavesThem()
        {
            var result = await _service.CreateAsync(_nikos.Id, Hours(DayOfWeek.Tuesday, "09:00", "17:00"));

            Assert.Equal(DayOfWeek.Tuesday, result.DayOfWeek);
            Assert.Equal(new TimeOnly(17, 0), result.EndTime);
        }

        [Fact]
        public async Task CreateAsync_EndNotAfterStart_ThrowsInvalidArgument()
        {
            await Assert.ThrowsAsync<InvalidArgumentException>(
                () => _service.CreateAsync(_nikos.Id, Hours(DayOfWeek.Tuesday, "12:00", "12:00")));
        }

        [Fact]
        public async Task CreateAsync_NotOnSlotGrid_ThrowsInvalidArgument()
        {
            await Assert.ThrowsAsync<InvalidArgumentException>(
                () => _service.CreateAsync(_nikos.Id, Hours(DayOfWeek.Tuesday, "09:10", "17:00")));
        }

        [Fact]
        public async Task CreateAsync_ShopClosedThatDay_ThrowsInvalidArgument()
        {
            await Assert.ThrowsAsync<InvalidArgumentException>(
                () => _service.CreateAsync(_nikos.Id, Hours(DayOfWeek.Monday, "09:00", "17:00")));
        }

        [Fact]
        public async Task CreateAsync_OutsideShopHours_ThrowsInvalidArgument()
        {
            await Assert.ThrowsAsync<InvalidArgumentException>(
                () => _service.CreateAsync(_nikos.Id, Hours(DayOfWeek.Tuesday, "07:00", "12:00")));
        }

        [Fact]
        public async Task CreateAsync_DayAlreadyExists_ThrowsAlreadyExists()
        {
            await _service.CreateAsync(_nikos.Id, Hours(DayOfWeek.Tuesday, "09:00", "13:00"));

            await Assert.ThrowsAsync<EntityAlreadyExistsException>(
                () => _service.CreateAsync(_nikos.Id, Hours(DayOfWeek.Tuesday, "14:00", "17:00")));
        }

        [Fact]
        public async Task CreateAsync_UnknownBarber_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(
                () => _service.CreateAsync(Guid.NewGuid(), Hours(DayOfWeek.Tuesday, "09:00", "17:00")));
        }

        // ---- UpdateAsync ----

        [Fact]
        public async Task UpdateAsync_SameDay_IsAllowed()
        {
            var created = await _service.CreateAsync(_nikos.Id, Hours(DayOfWeek.Tuesday, "09:00", "17:00"));

            // The row itself must not count as "the day already exists".
            var result = await _service.UpdateAsync(_nikos.Id, created.Id, Hours(DayOfWeek.Tuesday, "10:00", "14:00"));

            Assert.Equal(new TimeOnly(10, 0), result.StartTime);
        }

        [Fact]
        public async Task UpdateAsync_ToDayOfAnotherRow_ThrowsAlreadyExists()
        {
            await _service.CreateAsync(_nikos.Id, Hours(DayOfWeek.Tuesday, "09:00", "17:00"));
            var saturday = await _service.CreateAsync(_nikos.Id, Hours(DayOfWeek.Saturday, "09:00", "15:00"));

            await Assert.ThrowsAsync<EntityAlreadyExistsException>(
                () => _service.UpdateAsync(_nikos.Id, saturday.Id, Hours(DayOfWeek.Tuesday, "09:00", "15:00")));
        }

        // ---- Reads and delete ----

        [Fact]
        public async Task GetAllAsync_SortedByDay()
        {
            await _service.CreateAsync(_nikos.Id, Hours(DayOfWeek.Saturday, "09:00", "15:00"));
            await _service.CreateAsync(_nikos.Id, Hours(DayOfWeek.Tuesday, "09:00", "17:00"));

            var result = await _service.GetAllAsync(_nikos.Id);

            Assert.Equal(new[] { DayOfWeek.Tuesday, DayOfWeek.Saturday }, result.Select(w => w.DayOfWeek));
        }

        [Fact]
        public async Task GetByIdAsync_OtherBarbersRow_ThrowsNotFound()
        {
            var giorgos = new Barber { Firstname = "Giorgos", Lastname = "Alexiou" };
            _context.Barbers.Add(giorgos);
            _context.SaveChanges();
            var created = await _service.CreateAsync(_nikos.Id, Hours(DayOfWeek.Tuesday, "09:00", "17:00"));

            await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.GetByIdAsync(giorgos.Id, created.Id));
        }

        [Fact]
        public async Task GetByIdAsync_ReturnsTheRow()
        {
            var created = await _service.CreateAsync(_nikos.Id, Hours(DayOfWeek.Tuesday, "09:00", "17:00"));

            var result = await _service.GetByIdAsync(_nikos.Id, created.Id);

            Assert.Equal(DayOfWeek.Tuesday, result.DayOfWeek);
        }

        [Fact]
        public async Task DeleteAsync_RemovesTheRow()
        {
            var created = await _service.CreateAsync(_nikos.Id, Hours(DayOfWeek.Tuesday, "09:00", "17:00"));

            await _service.DeleteAsync(_nikos.Id, created.Id);

            Assert.False(_context.WorkingHours.Any(w => w.Id == created.Id)); // real delete, not soft delete
        }

        private static WorkingHoursUpsertDTO Hours(DayOfWeek day, string start, string end) =>
            new() { DayOfWeek = day, StartTime = TimeOnly.Parse(start), EndTime = TimeOnly.Parse(end) };
    }
}
