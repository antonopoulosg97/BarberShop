namespace BarberShop.DTO
{
    public record WorkingHoursReadDTO
    {
        public Guid Id { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
        public DayOfWeek DayOfWeek { get; set; }

    }
}
