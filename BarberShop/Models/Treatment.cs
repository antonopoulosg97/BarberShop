namespace BarberShop.Models
{
    public class Treatment : BaseEntity
    {
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int DurationMin { get; set; }
        public bool IsDeleted { get; set; }

        public ICollection<Appointment> Appointments { get; set; } = new HashSet<Appointment>();
        public ICollection<Barber> Barbers { get; set; } = new HashSet<Barber>();
    }
}
