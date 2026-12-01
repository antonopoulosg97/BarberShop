using BarberShop.Data;
using Microsoft.EntityFrameworkCore;

namespace BarberShop.Services
{
    public class HolidayService : IHolidayService
    {
        private readonly BarberContext _context;
        public HolidayService(BarberContext context)
        {
            _context = context;
        }
        public List<(DateOnly Date, string Name)> GetMovableHolidays(int year)
        {
            DateOnly easter = GetOrthodoxEaster(year);
            return new List<(DateOnly Date, string Name)> 
            {
                (easter.AddDays(-48), "Καθαρά Δευτέρα"),
                (easter.AddDays(-2), "Μεγάλη Παρασκευή"),
                (easter, "Κυριακή του Πάσχα"),
                (easter.AddDays(+1), "Δευτέρα του Πάσχα"),
                (easter.AddDays(+50), "Αγίου Πνεύματος")
            };
        }

        public DateOnly GetOrthodoxEaster(int year)
        {
            int a = year % 4;
            int b = year % 7;
            int c = year % 19;

            int d = (19 * c + 15) % 30;
            int e = (2 * a + 4 * b - d + 34) % 7;

            int month = (d + e + 114) / 31;

            int day = ((d + e + 114) % 31) + 1;

            return new DateOnly(year, month, day).AddDays(13);
        }

        public async Task<bool> IsHolidayAsync(DateOnly date)
        {
            if (GetMovableHolidays(date.Year).Any(t => t.Date == date)) return true;

            return await _context.Holidays.AnyAsync(h => h.Day == date.Day && h.Month == date.Month);
        }
    }
}
