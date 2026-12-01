namespace BarberShop.Models
{
    public class WorkingHours : BaseEntity
    {
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
        public DayOfWeek DayOfWeek { get; set; }

        public Guid BarberId { get; set; }
        public Barber Barber { get; set; } = null!;
    }
}
