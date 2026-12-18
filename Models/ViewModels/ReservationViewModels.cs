namespace AirlineReservationSystem.Models.ViewModels
{
    public class FlightSearchViewModel
    {
        public string? Origin { get; set; }
        public string? Destination { get; set; }
        public DateTime? DepartureDate { get; set; }

        public List<Airport> Airports { get; set; } = new();
        public List<FlightResultItem> Flights { get; set; } = new();
    }

    public class FlightResultItem
    {
        public Flight Flight { get; set; } = null!;
        public int AvailableEconomySeats { get; set; }
        public int AvailableBusinessSeats { get; set; }
    }

    public class SeatMapViewModel
    {
        public Flight Flight { get; set; } = null!;
        public List<Seat> Seats { get; set; } = new();
        public string CurrentUserId { get; set; } = string.Empty;
        public int? MyLockedSeatId { get; set; }
        public DateTime? MyLockExpiresAtUtc { get; set; }
    }

    public class ConfirmBookingViewModel
    {
        public int FlightId { get; set; }
        public int SeatId { get; set; }
        public string PassengerName { get; set; } = string.Empty;
        public string PassportNumber { get; set; } = string.Empty;
    }

    public class BookingLookupViewModel
    {
        public string? Pnr { get; set; }
        public string? Email { get; set; }
        public Booking? Booking { get; set; }
        public bool Searched { get; set; }
    }
}
