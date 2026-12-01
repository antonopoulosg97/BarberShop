namespace BarberShop.DTO
{
    public record BarberReadDTO
    {
        public Guid Id { get; set; }
        public string Firstname { get; set; } = null!;
        public string Lastname { get; set; } = null!;
    }
}
