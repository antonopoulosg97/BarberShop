using System.ComponentModel.DataAnnotations;

namespace BarberShop.DTO
{
    public record AppointmentCreateDTO
    {
        [Required]
        public Guid? BarberId { get; set; }
        [Required]
        public Guid? CustomerId { get; set; }
        [Required]
        public Guid? TreatmentId { get; set; }
        [Required]
        public DateTime? Start { get; set; }
    }
}
