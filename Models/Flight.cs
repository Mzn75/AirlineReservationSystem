using System.ComponentModel.DataAnnotations;

namespace AirlineReservationSystem.Models
{
    public class Flight
    {
        public int Id { get; set; }

        [Required, StringLength(10)]
        public string FlightNumber { get; set; } = string.Empty;

        [Required, StringLength(60)]
        public string Aircraft { get; set; } = "Boeing 787-9 Dreamliner";

        public int OriginAirportId { get; set; }
        public Airport OriginAirport { get; set; } = null!;

        public int DestinationAirportId { get; set; }
        public Airport DestinationAirport { get; set; } = null!;

        public DateTime DepartureTime { get; set; }
        public DateTime ArrivalTime { get; set; }

        public decimal EconomyPrice { get; set; }
        public decimal BusinessPrice { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<Seat> Seats { get; set; } = new List<Seat>();
        public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    }
}
