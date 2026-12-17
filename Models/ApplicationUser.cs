using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace AirlineReservationSystem.Models
{
    public class ApplicationUser : IdentityUser
    {
        [Required, StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string PassportNumber { get; set; } = string.Empty;

        public int LoyaltyPoints { get; set; } = 0;

        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    }
}
