using AirlineReservationSystem.Models.Enums;
using System.ComponentModel.DataAnnotations;
using static AirlineReservationSystem.Models.Enums.Enums;

namespace AirlineReservationSystem.Models
{
    public class Seat
    {
        public int Id { get; set; }

        public int FlightId { get; set; }
        public Flight Flight { get; set; } = null!;

        [Required, StringLength(4)]
        public string SeatNumber { get; set; } = string.Empty;

        public CabinClass CabinClass { get; set; } = CabinClass.Economy;
        public SeatStatus Status { get; set; } = SeatStatus.Available;

        // 10-minute ACID hold metadata (REQ-5 & REQ-9)
        public DateTime? LockedUntil { get; set; }
        public string? LockedByUserId { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}
