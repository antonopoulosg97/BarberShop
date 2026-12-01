using System.ComponentModel.DataAnnotations;

namespace BarberShop.DTO
{
    public record BarberUpsertDTO
    {
        [Required(ErrorMessage = "The {0} field is required.")]
        [StringLength(30, MinimumLength = 2, ErrorMessage = "The {0} must be between {2} and {1} characters.")]
        public string Firstname { get; set; } = null!;
        [Required(ErrorMessage = "The {0} field is required.")]
        [StringLength(30, MinimumLength = 2, ErrorMessage = "The {0} must be between {2} and {1} characters.")]
        public string Lastname { get; set; } = null!;
    }
}
