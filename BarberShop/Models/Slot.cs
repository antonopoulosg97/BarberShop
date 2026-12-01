namespace BarberShop.Models
{
    public class Slot 
    {
        public Guid Id { get; set; }
        public DateTime Start { get; set; }


        public Guid AppointmentId { get; set; }
        public Appointment Appointment { get; set; } = null!;

        public Guid BarberId { get; set; }
        public Barber Barber { get; set; } = null!;
    }
}
