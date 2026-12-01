namespace BarberShop.Models
{
    public class Holiday 
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public int Day { get; set; }
        public int Month { get; set; }
    }
}
