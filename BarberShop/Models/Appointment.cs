using BarberShop.Enums;

namespace BarberShop.Models
{
    public class Appointment : BaseEntity
    {
        public AppointmentStatus Status { get; set; } = AppointmentStatus.Booked;



        public ICollection<Slot> Slots { get; set; } = new HashSet<Slot>();

        public Guid BarberId { get; set; }
        public Barber Barber { get; set; } = null!;

        public Guid CustomerId { get; set; }
        public Customer Customer { get; set; } = null!;

        public Guid TreatmentId { get; set; }
        public Treatment Treatment { get; set; } = null!;
    }
}
