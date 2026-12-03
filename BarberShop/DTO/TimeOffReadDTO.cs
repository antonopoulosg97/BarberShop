namespace BarberShop.DTO
{
    public record TimeOffReadDTO
    {
        public Guid Id { get; set; }
        public DateOnly StartDate { get; set; }
        public DateOnly EndDate { get; set; }
        public string? Reason { get; set; }
        public Guid BarberId { get; set; }

        public string BarberFirstname { get; set; } = null!;
        public string BarberLastname { get; set; } = null!;
    }
}
