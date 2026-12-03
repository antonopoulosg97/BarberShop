using System.ComponentModel.DataAnnotations;

namespace BarberShop.DTO
{
    public record TimeOffCreateDTO
    {   
        public required DateOnly StartDate { get; set; }
        public required DateOnly EndDate { get; set; }
        [StringLength(200, ErrorMessage = "The {0} must be maximum {1} characters.")]
        public string? Reason { get; set; }
    }
}
