using System.ComponentModel.DataAnnotations;
using BarberShop.Configuration;

namespace BarberShop.DTO
{
    public record TreatmentUpsertDTO
    {
        [Required(ErrorMessage = "The {0} field is required.")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "The {0} must be between {2} and {1} characters.")]
        public string Name { get; set; } = null!;
        [StringLength(200, ErrorMessage = "The {0} must be maximum {1} characters.")]
        public string? Description { get; set; }
        [Range(0.01, 9999.99, ErrorMessage = "The {0} must be between {1} and {2}.")]
        public decimal Price { get; set; }
        [Range(BookingOptions.SlotMinutes, 480, ErrorMessage = "The {0} must be between {1} and {2} minutes.")]
        public int DurationMin { get; set; }
       

    }
}
