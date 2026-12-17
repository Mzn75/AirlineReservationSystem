using System.ComponentModel.DataAnnotations;
using static AirlineReservationSystem.Models.Enums.Enums;

namespace AirlineReservationSystem.Models
{
    public class Ticket
    {
        public int Id { get; set; }

        [Required, StringLength(16)]
        public string TicketNumber { get; set; } = string.Empty;

        public int BookingId { get; set; }
        public Booking Booking { get; set; } = null!;

        public int SeatId { get; set; }
        public Seat Seat { get; set; } = null!;

        [Required, StringLength(100)]
        public string PassengerName { get; set; } = string.Empty;

        [Required, StringLength(20)]
        public string PassportNumber { get; set; } = string.Empty;

        public CabinClass CabinClass { get; set; }
        public decimal Fare { get; set; }
        public bool IsCheckedIn { get; set; } = false;
        public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    }
}
