namespace BarberShop.Services
{
    public interface IAvailabilityService
    {
        Task<List<DateTime>> GetAvailableSlotsAsync(Guid barberId, DateOnly date, Guid treatmentId);
    }
}
