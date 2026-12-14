using BarberShop.Data;
using BarberShop.DTO;
using BarberShop.Enums;
using BarberShop.Exceptions;
using BarberShop.Models;
using BarberShop.Services;
using static BarberShop.Tests.TestSupport;

namespace BarberShop.Tests
{
    public class CustomerServiceTests : IDisposable
    {
        private readonly BarberContext _context;
        private readonly CustomerService _service;

        public CustomerServiceTests()
        {
            _context = CreateContext();
            _service = new CustomerService(CreateMapper(), _context);
        }

        public void Dispose() => _context.Dispose();

        [Fact]
        public async Task CreateAsync_NewEmail_SavesCustomer()
        {
            var result = await _service.CreateAsync(Upsert("Maria", "Kosta", "maria@test.gr"));

            Assert.NotEqual(Guid.Empty, result.Id);
            Assert.Equal("maria@test.gr", result.Email);
        }

        [Fact]
        public async Task CreateAsync_EmailInUse_ThrowsAlreadyExists()
        {
            AddCustomer("Maria", "Kosta", "maria@test.gr");

            await Assert.ThrowsAsync<EntityAlreadyExistsException>(
                () => _service.CreateAsync(Upsert("Eleni", "Nikou", "maria@test.gr")));
        }

        [Fact]
        public async Task CreateAsync_EmailOfDeletedCustomer_IsAllowed()
        {
            AddCustomer("Maria", "Kosta", "maria@test.gr", isDeleted: true);

            var result = await _service.CreateAsync(Upsert("Eleni", "Nikou", "maria@test.gr"));

            Assert.Equal("Eleni", result.Firstname);
        }

        [Fact]
        public async Task UpdateAsync_KeepingOwnEmail_IsAllowed()
        {
            var maria = AddCustomer("Maria", "Kosta", "maria@test.gr");

            var result = await _service.UpdateAsync(maria.Id, Upsert("Maria", "Papa", "maria@test.gr"));

            Assert.Equal("Papa", result.Lastname);
        }

        [Fact]
        public async Task UpdateAsync_EmailOfAnotherCustomer_ThrowsAlreadyExists()
        {
            AddCustomer("Maria", "Kosta", "maria@test.gr");
            var eleni = AddCustomer("Eleni", "Nikou", "eleni@test.gr");

            await Assert.ThrowsAsync<EntityAlreadyExistsException>(
                () => _service.UpdateAsync(eleni.Id, Upsert("Eleni", "Nikou", "maria@test.gr")));
        }

        [Fact]
        public async Task UpdateAsync_UnknownId_ThrowsNotFound()
        {
            await Assert.ThrowsAsync<EntityNotFoundException>(
                () => _service.UpdateAsync(Guid.NewGuid(), Upsert("A", "B", "a@test.gr")));
        }

        [Fact]
        public async Task DeleteAsync_SoftDeletesAndHidesIt()
        {
            var maria = AddCustomer("Maria", "Kosta", "maria@test.gr");

            await _service.DeleteAsync(maria.Id);

            Assert.True(_context.Customers.Single(c => c.Id == maria.Id).IsDeleted);
            await Assert.ThrowsAsync<EntityNotFoundException>(() => _service.GetByIdAsync(maria.Id));
        }

        [Fact]
        public async Task GetAllAsync_DefaultSort_IsByLastnameAndSkipsDeleted()
        {
            AddCustomer("Maria", "Kosta", "maria@test.gr");
            AddCustomer("Eleni", "Alexiou", "eleni@test.gr");
            AddCustomer("Old", "Aaa", "old@test.gr", isDeleted: true);

            var page = await _service.GetAllAsync(pageNumber: 1, pageSize: 20, sortBy: null, descending: false);

            Assert.Equal(new[] { "Alexiou", "Kosta" }, page.Data.Select(c => c.Lastname));
            Assert.Equal(2, page.TotalRecords);
        }

        [Fact]
        public async Task GetAllAsync_SecondPage_ReturnsTheRest()
        {
            AddCustomer("A", "Alpha", "a@test.gr");
            AddCustomer("B", "Beta", "b@test.gr");
            AddCustomer("C", "Gamma", "c@test.gr");

            var page = await _service.GetAllAsync(pageNumber: 2, pageSize: 2, sortBy: CustomerSortBy.Lastname, descending: false);

            Assert.Equal("Gamma", Assert.Single(page.Data).Lastname);
            Assert.Equal(3, page.TotalRecords);
            Assert.Equal(2, page.TotalPages);
        }

        [Fact]
        public async Task GetAllAsync_SortByEmailDescending()
        {
            AddCustomer("A", "Alpha", "a@test.gr");
            AddCustomer("C", "Gamma", "c@test.gr");
            AddCustomer("B", "Beta", "b@test.gr");

            var page = await _service.GetAllAsync(pageNumber: 1, pageSize: 20, sortBy: CustomerSortBy.Email, descending: true);

            Assert.Equal(new[] { "c@test.gr", "b@test.gr", "a@test.gr" }, page.Data.Select(c => c.Email));
        }

        [Fact]
        public async Task GetAllAsync_PagePastTheEnd_ReturnsEmptyData()
        {
            AddCustomer("Maria", "Kosta", "maria@test.gr");

            var page = await _service.GetAllAsync(pageNumber: 5, pageSize: 20, sortBy: CustomerSortBy.Firstname, descending: false);

            Assert.Empty(page.Data);
            Assert.Equal(1, page.TotalRecords);
        }

        // ---- helpers ----

        private Customer AddCustomer(string firstname, string lastname, string email, bool isDeleted = false)
        {
            var customer = new Customer { Firstname = firstname, Lastname = lastname, Email = email, PhoneNumber = "6900000000", IsDeleted = isDeleted };
            _context.Customers.Add(customer);
            _context.SaveChanges();
            return customer;
        }

        private static CustomerUpsertDTO Upsert(string firstname, string lastname, string email) =>
            new() { Firstname = firstname, Lastname = lastname, Email = email, PhoneNumber = "6900000000" };
    }
}
