using BarberShop.Enums;

namespace BarberShop.DTO
{
    public record AppointmentReadDTO
    {
        public Guid Id { get; set; }
        public Guid BarberId { get; set; }
        public string BarberFirstname { get; set; } = null!;
        public string BarberLastname { get; set; } = null!;
        public Guid CustomerId { get; set; }
        public string CustomerFirstname { get; set; } = null!;
        public string CustomerLastname { get; set; } = null!;
        public Guid TreatmentId { get; set; }
        public string TreatmentName { get; set; } = null!;
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public AppointmentStatus Status { get; set; }
    }
}
