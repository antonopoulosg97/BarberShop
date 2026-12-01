using System.ComponentModel.DataAnnotations;

namespace BarberShop.DTO
{
    public record CustomerUpsertDTO
    {
        [Required(ErrorMessage = "The {0} field is required.")]
        [StringLength(30, MinimumLength = 2, ErrorMessage = "The {0} must be between {2} and {1} characters.")]
        public string Firstname { get; set; } = null!;
        [Required(ErrorMessage = "The {0} field is required.")]
        [StringLength(30, MinimumLength = 2, ErrorMessage = "The {0} must be between {2} and {1} characters.")]
        public string Lastname { get; set; } = null!;
        [Required(ErrorMessage = "The {0} field is required.")]
        [StringLength(254, ErrorMessage = "The {0} must be maximum {1} characters.")]
        [EmailAddress(ErrorMessage = "The {0} is not a valid email address.")]
        public string Email { get; set; } =  null!;
        [Required(ErrorMessage = "The {0} field is required.")]
        [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "The {0} must be exactly 10 digits.")]
        public string PhoneNumber { get; set; } = null!;
    }
}
