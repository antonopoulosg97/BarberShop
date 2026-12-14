using System.ComponentModel.DataAnnotations;

namespace BarberShop.Configuration
{
    public class EmailOptions
    {
        [Required]
        public string Host { get; set; } = null!;
        [Range(1, 65535)]
        public int Port { get; set; }
        [Required]
        public string Username { get; set; } = null!;
        [Required]
        public string Password { get; set; } = null!;
        [Required, EmailAddress]
        public string FromAddress { get; set; } = null!;
        [Required]
        public string FromName { get; set; } = null!;
    }
}
