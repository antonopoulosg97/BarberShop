namespace BarberShop.DTO
{
    public record TreatmentReadDTO
    {
        public Guid Id{ get; set; }
        public string Name { get; set; } = null!;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int DurationMin { get; set; }

    }
}
