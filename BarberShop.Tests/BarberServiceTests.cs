using BarberShop.Data;
using BarberShop.DTO;
using BarberShop.Exceptions;
using BarberShop.Models;
using BarberShop.Services;
using static BarberShop.Tests.TestSupport;

namespace BarberShop.Tests
{
    public class BarberServiceTests : IDisposable
    {
        private readonly BarberContext _context;
        private readonly BarberService _service;
        private readonly Barber _nikos;
        private readonly Treatment _haircut;

        public BarberServiceTests()
        {
            _context = CreateContext();
            _nikos = new Barber { Firstname = "Nikos", Lastname = "Papadopoulos" };
            _haircut = new Treatment { Name = "Haircut", Price = 10m, DurationMin = 30 };
            _context.AddRange(_nikos, _haircut);
            _context.SaveChanges();

            _service = new BarberService(_context, CreateMapper());
        }

        public void Dispose() => _context.Dispose();

        [Fact]
        public async Task CreateAsync_SavesBarber()
        {
            var result = await _service.CreateAsync(new BarberUpsertDTO { Firstname = "Giorgos", Lastname = "Alexiou" });

            Assert.NotEqual(Guid.Empty, result.Id);
            Assert.Equal("Alexiou", result.Lastname);
        }

        [Fact]
        public async Task UpdateAsync_ChangesNames()
        {
            var result = await _service.UpdateAsync(_nikos.Id, new BarberUpsertDTO { Firstname = "Nick", Lastname = "Papas" });

            Assert.Equal("Nick", result.Firstname);
            Assert.Equal("Papas", (await _service.GetByIdAsync(_nikos.Id)).Lastname);
        }

        [Fact]
        public async Task UpdateAsync_UnknownId_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(
                () => _service.UpdateAsync(Guid.NewGuid(), new BarberUpsertDTO { Firstname = "A", Lastname = "B" }));
        }

        [Fact]
        public async Task DeleteAsync_SoftDeletesAndHidesIt()
        {
            await _service.DeleteAsync(_nikos.Id);

            Assert.True(_context.Barbers.Single(b => b.Id == _nikos.Id).IsDeleted);
            Assert.Empty(await _service.GetAllAsync());
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.GetByIdAsync(_nikos.Id));
        }

        [Fact]
        public async Task GetBarberTreatmentsAsync_ExcludesDeletedTreatments()
        {
            var oldShave = new Treatment { Name = "Old shave", Price = 5m, DurationMin = 15, IsDeleted = true };
            _nikos.Treatments.Add(_haircut);
            _nikos.Treatments.Add(oldShave);
            _context.SaveChanges();

            var result = await _service.GetBarberTreatmentsAsync(_nikos.Id);

            Assert.Equal("Haircut", Assert.Single(result).Name);
        }

        [Fact]
        public async Task GetBarberTreatmentsAsync_UnknownBarber_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.GetBarberTreatmentsAsync(Guid.NewGuid()));
        }

        [Fact]
        public async Task AddTreatmentToBarberAsync_AddsItAndReturnsTheList()
        {
            var result = await _service.AddTreatmentToBarberAsync(_nikos.Id, _haircut.Id);

            Assert.Equal(_haircut.Id, Assert.Single(result).Id);
        }

        [Fact]
        public async Task AddTreatmentToBarberAsync_AlreadyAssigned_ThrowsAlreadyExists()
        {
            await _service.AddTreatmentToBarberAsync(_nikos.Id, _haircut.Id);

            await Assert.ThrowsAsync<EntityAlreadyExistsException>(
                () => _service.AddTreatmentToBarberAsync(_nikos.Id, _haircut.Id));
        }

        [Fact]
        public async Task AddTreatmentToBarberAsync_DeletedTreatment_ThrowsNotFound()
        {
            _haircut.IsDeleted = true;
            _context.SaveChanges();

            await Assert.ThrowsAsync<EntityNotFoundException>(
                () => _service.AddTreatmentToBarberAsync(_nikos.Id, _haircut.Id));
        }

        [Fact]
        public async Task RemoveTreatmentFromBarberAsync_RemovesIt()
        {
            await _service.AddTreatmentToBarberAsync(_nikos.Id, _haircut.Id);

            await _service.RemoveTreatmentFromBarberAsync(_nikos.Id, _haircut.Id);

            Assert.Empty(await _service.GetBarberTreatmentsAsync(_nikos.Id));
        }

        [Fact]
        public async Task RemoveTreatmentFromBarberAsync_NotAssigned_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(
                () => _service.RemoveTreatmentFromBarberAsync(_nikos.Id, _haircut.Id));
        }

        [Fact]
        public async Task GetAllAsync_ReturnsOnlyBarbersThatAreNotDeleted()
        {
            _context.Barbers.Add(new Barber { Firstname = "Old", Lastname = "Barber", IsDeleted = true });
            _context.SaveChanges();

            var result = await _service.GetAllAsync();

            Assert.Equal("Nikos", Assert.Single(result).Firstname);
        }
    }
}
