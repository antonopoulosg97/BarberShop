namespace BarberShop.Models
{
    public class Customer : BaseEntity
    {
        public string Firstname { get; set; } = null!;
        public string Lastname { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string PhoneNumber { get; set; } = null!;
        public bool IsDeleted { get; set; }


        public ICollection<Appointment> Appointments { get; set; } = new HashSet<Appointment>();
    }
}
