using System.ComponentModel.DataAnnotations;
using AirlineReservationSystem.Models;

namespace AirlineReservationSystem.Models.ViewModels
{
    public class AdminDashboardViewModel
    {
        public decimal TotalRevenue { get; set; }
        public int ActiveFlightsCount { get; set; }
        public int ConfirmedBookingsCount { get; set; }
        public int CancelledBookingsCount { get; set; }
        public int OccupiedSeatsCount { get; set; }
        public int TotalSeatsCount { get; set; }
        public int ActiveSeatLocksCount { get; set; }

        public double LoadFactorPercent =>
            TotalSeatsCount == 0 ? 0 : Math.Round((double)OccupiedSeatsCount / TotalSeatsCount * 100, 1);

        public List<AdminFlightRowViewModel> UpcomingFlights { get; set; } = new();
        public List<Booking> RecentBookings { get; set; } = new();
    }

    public class AdminFlightRowViewModel
    {
        public Flight Flight { get; set; } = null!;
        public int TotalSeats { get; set; }
        public int OccupiedSeats { get; set; }
        public int LockedSeats { get; set; }
        public int BookingsCount { get; set; }

        public int OccupancyPercent =>
            TotalSeats == 0 ? 0 : (int)Math.Round((double)OccupiedSeats / TotalSeats * 100);
    }

    public class AdminFlightsPageViewModel
    {
        public string? Origin { get; set; }
        public string? Destination { get; set; }
        public DateTime? DepartureDate { get; set; }
        public string StatusFilter { get; set; } = "all";

        public List<Airport> Airports { get; set; } = new();
        public List<AdminFlightRowViewModel> Flights { get; set; } = new();
        public AdminFlightFormViewModel NewFlight { get; set; } = new();
    }

    public class AdminFlightFormViewModel
    {
        public int Id { get; set; }

        [Required, StringLength(12)]
        public string FlightNumber { get; set; } = string.Empty;

        [Required]
        public int OriginAirportId { get; set; }

        [Required]
        public int DestinationAirportId { get; set; }

        [Required]
        public DateTime DepartureTime { get; set; } = DateTime.Today.AddDays(7).AddHours(9);

        [Required]
        public DateTime ArrivalTime { get; set; } = DateTime.Today.AddDays(7).AddHours(13);

        [Required, StringLength(60)]
        public string Aircraft { get; set; } = "Airbus A350-900";

        [Range(1, 50000)]
        public decimal EconomyPrice { get; set; } = 450;

        [Range(1, 100000)]
        public decimal BusinessPrice { get; set; } = 1450;

        [Range(4, 30)]
        public int TotalRows { get; set; } = 10;
    }

    public class AdminAirportRowViewModel
    {
        public Airport Airport { get; set; } = null!;
        public int DepartureCount { get; set; }
        public int ArrivalCount { get; set; }
        public int TotalFlights => DepartureCount + ArrivalCount;
    }

    public class AdminAirportFormViewModel
    {
        public int Id { get; set; }

        [Required, StringLength(3, MinimumLength = 3)]
        public string IataCode { get; set; } = string.Empty;

        [Required, StringLength(120)]
        public string Name { get; set; } = string.Empty;

        [Required, StringLength(80)]
        public string City { get; set; } = string.Empty;

        [Required, StringLength(80)]
        public string Country { get; set; } = string.Empty;
    }

    public class AdminBookingsPageViewModel
    {
        public string? Query { get; set; }
        public string StatusFilter { get; set; } = "all";
        public List<Booking> Bookings { get; set; } = new();
    }
}
