namespace BarberShop.DTO
{
    public record AppointmentCreateDTO
    {
        public required Guid BarberId { get; set; }
        
        public required Guid CustomerId { get; set; }
        
        public required Guid TreatmentId { get; set; }
        
        public required DateTime Start { get; set; }
    }
}
