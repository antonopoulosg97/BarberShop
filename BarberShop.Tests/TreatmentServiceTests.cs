using BarberShop.Data;
using BarberShop.DTO;
using BarberShop.Exceptions;
using BarberShop.Models;
using BarberShop.Services;
using static BarberShop.Tests.TestSupport;

namespace BarberShop.Tests
{
    public class TreatmentServiceTests : IDisposable
    {
        private readonly BarberContext _context;
        private readonly TreatmentService _service;
        private readonly Treatment _haircut;

        public TreatmentServiceTests()
        {
            _context = CreateContext();
            _haircut = new Treatment { Name = "Haircut", Price = 10m, DurationMin = 30 };
            _context.Treatments.Add(_haircut);
            _context.SaveChanges();

            _service = new TreatmentService(_context, CreateMapper());
        }

        public void Dispose() => _context.Dispose();

        [Fact]
        public async Task CreateAsync_ValidDuration_SavesTreatment()
        {
            var result = await _service.CreateAsync(Upsert("Beard", 45));

            Assert.NotEqual(Guid.Empty, result.Id);
            Assert.Equal(45, result.DurationMin);
        }

        [Theory]
        [InlineData(10)]
        [InlineData(20)]
        [InlineData(50)]
        public async Task CreateAsync_DurationNotMultipleOf15_ThrowsInvalidArgument(int durationMin)
        {
            await Assert.ThrowsAsync<InvalidArgumentException>(() => _service.CreateAsync(Upsert("Beard", durationMin)));
        }

        [Fact]
        public async Task UpdateAsync_ChangesFields()
        {
            var result = await _service.UpdateAsync(_haircut.Id, Upsert("Long haircut", 60));

            Assert.Equal("Long haircut", result.Name);
            Assert.Equal(60, result.DurationMin);
        }

        [Fact]
        public async Task UpdateAsync_InvalidDuration_ThrowsInvalidArgument()
        {
            await Assert.ThrowsAsync<InvalidArgumentException>(() => _service.UpdateAsync(_haircut.Id, Upsert("Haircut", 25)));
        }

        [Fact]
        public async Task UpdateAsync_UnknownId_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.UpdateAsync(Guid.NewGuid(), Upsert("X", 30)));
        }

        [Fact]
        public async Task DeleteAsync_SoftDeletesAndHidesIt()
        {
            await _service.DeleteAsync(_haircut.Id);

            Assert.True(_context.Treatments.Single(t => t.Id == _haircut.Id).IsDeleted);
            Assert.Empty(await _service.GetAllAsync());
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.GetByIdAsync(_haircut.Id));
        }

        [Fact]
        public async Task GetByIdAsync_ReturnsTheTreatment()
        {
            var result = await _service.GetByIdAsync(_haircut.Id);

            Assert.Equal("Haircut", result.Name);
        }

        private static TreatmentUpsertDTO Upsert(string name, int durationMin) =>
            new() { Name = name, Price = 15m, DurationMin = durationMin };
    }
}
