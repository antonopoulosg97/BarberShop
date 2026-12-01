namespace BarberShop.Services
{
    public interface IHolidayService
    {
        DateOnly GetOrthodoxEaster(int year);
        List<(DateOnly Date, string Name)> GetMovableHolidays(int year);
        Task<bool> IsHolidayAsync(DateOnly date);
    }
}
