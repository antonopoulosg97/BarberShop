using System.ComponentModel.DataAnnotations;

namespace BarberShop.DTO
{
    public record WorkingHoursUpsertDTO
    {
        [Required]
        public TimeOnly? StartTime { get; set; }
        [Required]
        public TimeOnly? EndTime { get; set; }
        [Required]
        [EnumDataType(typeof(DayOfWeek))]
        public DayOfWeek? DayOfWeek { get; set; }
    }
}
