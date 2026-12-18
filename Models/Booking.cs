using System.ComponentModel.DataAnnotations;
using System.Net.Sockets;
using static AirlineReservationSystem.Models.Enums;

namespace AirlineReservationSystem.Models
{
    public class Booking
    {
        public int Id { get; set; }

        [Required, StringLength(8)]
        public string Pnr { get; set; } = string.Empty;

        [Required]
        public string UserId { get; set; } = string.Empty;
        public ApplicationUser User { get; set; } = null!;

        public int FlightId { get; set; }
        public Flight Flight { get; set; } = null!;

        public int? ReturnFlightId { get; set; }
        public Flight? ReturnFlight { get; set; }
        public bool IsRoundTrip => ReturnFlightId.HasValue;

        public decimal TotalAmount { get; set; }
        public BookingStatus Status { get; set; } = BookingStatus.Pending;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Practical extras: payment tracking + issued tickets
        public string? PaymentReference { get; set; }
        public DateTime? PaidAt { get; set; }

        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    }
}
