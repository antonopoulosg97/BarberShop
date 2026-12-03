namespace BarberShop.Models
{
    public class TimeOff : BaseEntity
    {
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public string? Reason { get; set; }
        public bool IsDeleted { get; set; } 

        public Guid BarberId { get; set; }
        public Barber Barber { get; set; } = null!;
    }
}
