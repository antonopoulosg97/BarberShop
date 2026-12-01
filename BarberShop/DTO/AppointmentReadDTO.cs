using BarberShop.Enums;

namespace BarberShop.DTO
{
    public record AppointmentReadDTO
    {
        public Guid Id { get; set; }
        public Guid BarberId { get; set; }
        public Guid CustomerId { get; set; }
        public Guid TreatmentId { get; set; }
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public AppointmentStatus Status { get; set; }
    }
}
