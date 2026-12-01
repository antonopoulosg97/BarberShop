namespace BarberShop.Models
{
    public class Barber : BaseEntity
    {
        public string Firstname { get; set; } = null!;
        public string Lastname { get; set; } = null!;
        public bool IsDeleted { get; set; }

        public ICollection<WorkingHours> WorkingHours { get; set; } = new HashSet<WorkingHours>();
        public ICollection<TimeOff> TimeOffs { get; set; } = new HashSet<TimeOff>();
        public ICollection<Appointment> Appointments { get; set; } = new HashSet<Appointment>();
        public ICollection<Treatment> Treatments { get; set; } = new HashSet<Treatment>();
        public ICollection<Slot> Slots { get; set; } = new HashSet<Slot>();
    }
}
