using System.ComponentModel.DataAnnotations;

namespace BarberShop.Configuration
{
    public class BookingOptions
    {
        // Σταθερά, όχι ρύθμιση: η αλλαγή της επηρεάζει τα αποθηκευμένα slots.
        public const int SlotMinutes = 15;

        [Range(1, 365)] public int MaxDaysAhead { get; set; }
        [Range(0, 1440)] public int MinMinutesAhead { get; set; }
    }
}