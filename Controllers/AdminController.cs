using AirlineReservationSystem.Data;
using AirlineReservationSystem.Models;
using AirlineReservationSystem.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static AirlineReservationSystem.Models.Enums;

namespace AirlineReservationSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index() => RedirectToAction(nameof(Dashboard));

        // Operations Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var nowUtc = DateTime.UtcNow;
            var nowLocal = DateTime.Now;

            var bookings = await _context.Bookings
                .Include(b => b.Flight).ThenInclude(f => f.OriginAirport)
                .Include(b => b.Flight).ThenInclude(f => f.DestinationAirport)
                .Include(b => b.ReturnFlight).ThenInclude(f => f!.OriginAirport)
                .Include(b => b.ReturnFlight).ThenInclude(f => f!.DestinationAirport)
                .Include(b => b.Tickets).ThenInclude(t => t.Seat)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            var seats = await _context.Seats.AsNoTracking().ToListAsync();

            var upcomingFlightEntities = await _context.Flights
                .Include(f => f.OriginAirport)
                .Include(f => f.DestinationAirport)
                .Include(f => f.Seats)
                .Where(f => f.DepartureTime >= nowLocal)
                .OrderBy(f => f.DepartureTime)
                .Take(6)
                .ToListAsync();

            var vm = new AdminDashboardViewModel
            {
                TotalRevenue = bookings
                    .Where(b => b.Status == BookingStatus.Confirmed)
                    .Sum(b => b.TotalAmount),
                ActiveFlightsCount = await _context.Flights.CountAsync(f => f.DepartureTime >= nowLocal),
                ConfirmedBookingsCount = bookings.Count(b => b.Status == BookingStatus.Confirmed),
                CancelledBookingsCount = bookings.Count(b => b.Status == BookingStatus.Cancelled),
                OccupiedSeatsCount = seats.Count(s => s.Status == SeatStatus.Occupied),
                TotalSeatsCount = seats.Count,
                ActiveSeatLocksCount = seats.Count(s => s.Status == SeatStatus.Locked && s.LockedUntil > nowUtc),
                UpcomingFlights = upcomingFlightEntities.Select(f => new AdminFlightRowViewModel
                {
                    Flight = f,
                    TotalSeats = f.Seats.Count,
                    OccupiedSeats = f.Seats.Count(s => s.Status == SeatStatus.Occupied),
                    LockedSeats = f.Seats.Count(s => s.Status == SeatStatus.Locked && s.LockedUntil > nowUtc)
                }).ToList(),
                RecentBookings = bookings.Take(6).ToList()
            };

            return View(vm);
        }

        // Flights Schedule & Management
        public async Task<IActionResult> Flights(string? origin, string? destination, DateTime? departureDate, string status = "all")
        {
            var nowUtc = DateTime.UtcNow;
            var airports = await _context.Airports.OrderBy(a => a.IataCode).ToListAsync();

            var query = _context.Flights
                .Include(f => f.OriginAirport)
                .Include(f => f.DestinationAirport)
                .Include(f => f.Seats)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(origin))
                query = query.Where(f => f.OriginAirport.IataCode == origin);

            if (!string.IsNullOrWhiteSpace(destination))
                query = query.Where(f => f.DestinationAirport.IataCode == destination);

            if (departureDate.HasValue)
            {
                var d = departureDate.Value.Date;
                query = query.Where(f => f.DepartureTime.Date == d);
            }

            if (status == "upcoming")
                query = query.Where(f => f.DepartureTime >= DateTime.Now);
            else if (status == "past")
                query = query.Where(f => f.DepartureTime < DateTime.Now);

            var flights = await query.OrderBy(f => f.DepartureTime).ToListAsync();

            var flightIds = flights.Select(f => f.Id).ToList();
            var bookingCounts = await _context.Bookings
                .Where(b => b.Status == BookingStatus.Confirmed &&
                            (flightIds.Contains(b.FlightId) || (b.ReturnFlightId.HasValue && flightIds.Contains(b.ReturnFlightId.Value))))
                .ToListAsync();

            var vm = new AdminFlightsPageViewModel
            {
                Origin = origin,
                Destination = destination,
                DepartureDate = departureDate,
                StatusFilter = status,
                Airports = airports,
                Flights = flights.Select(f => new AdminFlightRowViewModel
                {
                    Flight = f,
                    TotalSeats = f.Seats.Count,
                    OccupiedSeats = f.Seats.Count(s => s.Status == SeatStatus.Occupied),
                    LockedSeats = f.Seats.Count(s => s.Status == SeatStatus.Locked && s.LockedUntil > nowUtc),
                    BookingsCount = bookingCounts.Count(b => b.FlightId == f.Id || b.ReturnFlightId == f.Id)
                }).ToList()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateFlight(AdminFlightFormViewModel model)
        {
            if (model.OriginAirportId == model.DestinationAirportId)
            {
                TempData["Error"] = "Origin and destination airports cannot be the same.";
                return RedirectToAction(nameof(Flights));
            }

            if (model.ArrivalTime <= model.DepartureTime)
            {
                TempData["Error"] = "Arrival time must be after departure time.";
                return RedirectToAction(nameof(Flights));
            }

            var flightNumber = model.FlightNumber.Trim().ToUpperInvariant();
            if (await _context.Flights.AnyAsync(f => f.FlightNumber == flightNumber && f.DepartureTime.Date == model.DepartureTime.Date))
            {
                TempData["Error"] = $"Flight {flightNumber} already exists on {model.DepartureTime:dd MMM yyyy}.";
                return RedirectToAction(nameof(Flights));
            }

            await using var tx = await _context.Database.BeginTransactionAsync();

            var flight = new Flight
            {
                FlightNumber = flightNumber,
                OriginAirportId = model.OriginAirportId,
                DestinationAirportId = model.DestinationAirportId,
                DepartureTime = model.DepartureTime,
                ArrivalTime = model.ArrivalTime,
                Aircraft = model.Aircraft.Trim(),
                EconomyPrice = model.EconomyPrice,
                BusinessPrice = model.BusinessPrice
            };

            _context.Flights.Add(flight);
            await _context.SaveChangesAsync();

            // Auto-generate 2-2 cabin seats (Rows 1-2 Business, Rows 3+ Economy)
            var seats = new List<Seat>();
            var cols = new[] { "A", "B", "C", "D" };
            for (int row = 1; row <= model.TotalRows; row++)
            {
                var cabin = row <= 2 ? CabinClass.Business : CabinClass.Economy;
                foreach (var col in cols)
                {
                    seats.Add(new Seat
                    {
                        FlightId = flight.Id,
                        SeatNumber = $"{row}{col}",
                        CabinClass = cabin,
                        Status = SeatStatus.Available
                    });
                }
            }

            _context.Seats.AddRange(seats);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["Success"] = $"Flight {flight.FlightNumber} created with {seats.Count} seats.";
            return RedirectToAction(nameof(Flights));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditFlight(AdminFlightFormViewModel model)
        {
            var flight = await _context.Flights.FindAsync(model.Id);
            if (flight == null)
            {
                TempData["Error"] = "Flight not found.";
                return RedirectToAction(nameof(Flights));
            }

            if (model.ArrivalTime <= model.DepartureTime)
            {
                TempData["Error"] = "Arrival time must be after departure time.";
                return RedirectToAction(nameof(Flights));
            }

            flight.DepartureTime = model.DepartureTime;
            flight.ArrivalTime = model.ArrivalTime;
            flight.Aircraft = model.Aircraft.Trim();
            flight.EconomyPrice = model.EconomyPrice;
            flight.BusinessPrice = model.BusinessPrice;

            await _context.SaveChangesAsync();
            TempData["Success"] = $"Flight {flight.FlightNumber} updated.";
            return RedirectToAction(nameof(Flights));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteFlight(int id)
        {
            var flight = await _context.Flights
                .Include(f => f.Seats)
                .FirstOrDefaultAsync(f => f.Id == id);

            if (flight == null)
            {
                TempData["Error"] = "Flight not found.";
                return RedirectToAction(nameof(Flights));
            }

            var hasBookings = await _context.Bookings.AnyAsync(b => b.FlightId == id || b.ReturnFlightId == id);
            if (hasBookings)
            {
                TempData["Error"] = $"Cannot delete {flight.FlightNumber} because passenger bookings reference it.";
                return RedirectToAction(nameof(Flights));
            }

            _context.Seats.RemoveRange(flight.Seats);
            _context.Flights.Remove(flight);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Flight {flight.FlightNumber} removed.";
            return RedirectToAction(nameof(Flights));
        }

        // Airports & Hubs Management
        public async Task<IActionResult> Airports()
        {
            var airports = await _context.Airports
                .OrderBy(a => a.IataCode)
                .ToListAsync();

            var flights = await _context.Flights
                .AsNoTracking()
                .Select(f => new { f.OriginAirportId, f.DestinationAirportId })
                .ToListAsync();

            var vm = airports.Select(a => new AdminAirportRowViewModel
            {
                Airport = a,
                DepartureCount = flights.Count(f => f.OriginAirportId == a.Id),
                ArrivalCount = flights.Count(f => f.DestinationAirportId == a.Id)
            }).ToList();

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveAirport(AdminAirportFormViewModel model)
        {
            var code = model.IataCode.Trim().ToUpperInvariant();

            if (code.Length != 3)
            {
                TempData["Error"] = "IATA code must be exactly 3 letters.";
                return RedirectToAction(nameof(Airports));
            }

            if (model.Id == 0)
            {
                if (await _context.Airports.AnyAsync(a => a.IataCode == code))
                {
                    TempData["Error"] = $"Airport code {code} already exists.";
                    return RedirectToAction(nameof(Airports));
                }

                _context.Airports.Add(new Airport
                {
                    IataCode = code,
                    Name = model.Name.Trim(),
                    City = model.City.Trim(),
                    Country = model.Country.Trim()
                });
                TempData["Success"] = $"Airport {code} added.";
            }
            else
            {
                var airport = await _context.Airports.FindAsync(model.Id);
                if (airport == null)
                {
                    TempData["Error"] = "Airport not found.";
                    return RedirectToAction(nameof(Airports));
                }

                if (airport.IataCode != code && await _context.Airports.AnyAsync(a => a.IataCode == code))
                {
                    TempData["Error"] = $"Airport code {code} is already in use.";
                    return RedirectToAction(nameof(Airports));
                }

                airport.IataCode = code;
                airport.Name = model.Name.Trim();
                airport.City = model.City.Trim();
                airport.Country = model.Country.Trim();
                TempData["Success"] = $"Airport {code} updated.";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Airports));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAirport(int id)
        {
            var airport = await _context.Airports.FindAsync(id);
            if (airport == null)
            {
                TempData["Error"] = "Airport not found.";
                return RedirectToAction(nameof(Airports));
            }

            var linked = await _context.Flights.AnyAsync(f => f.OriginAirportId == id || f.DestinationAirportId == id);
            if (linked)
            {
                TempData["Error"] = $"Cannot delete {airport.IataCode} while flights use this hub.";
                return RedirectToAction(nameof(Airports));
            }

            _context.Airports.Remove(airport);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Airport {airport.IataCode} deleted.";
            return RedirectToAction(nameof(Airports));
        }

        // Passenger Bookings Management
        public async Task<IActionResult> Bookings(string? q, string status = "all")
        {
            var query = _context.Bookings
                .Include(b => b.Flight).ThenInclude(f => f.OriginAirport)
                .Include(b => b.Flight).ThenInclude(f => f.DestinationAirport)
                .Include(b => b.ReturnFlight).ThenInclude(f => f!.OriginAirport)
                .Include(b => b.ReturnFlight).ThenInclude(f => f!.DestinationAirport)
                .Include(b => b.Tickets).ThenInclude(t => t.Seat)
                .AsQueryable();

            if (status == "confirmed")
                query = query.Where(b => b.Status == BookingStatus.Confirmed);
            else if (status == "cancelled")
                query = query.Where(b => b.Status == BookingStatus.Cancelled);

            if (!string.IsNullOrWhiteSpace(q))
            {
                var term = q.Trim().ToUpperInvariant();
                query = query.Where(b =>
                    b.Pnr.ToUpper().Contains(term) ||
                    b.Flight.FlightNumber.ToUpper().Contains(term) ||
                    (b.ReturnFlight != null && b.ReturnFlight.FlightNumber.ToUpper().Contains(term)) ||
                    b.Tickets.Any(t => t.PassengerName.ToUpper().Contains(term) || t.PassportNumber.ToUpper().Contains(term)));
            }

            var vm = new AdminBookingsPageViewModel
            {
                Query = q,
                StatusFilter = status,
                Bookings = await query.OrderByDescending(b => b.CreatedAt).ToListAsync()
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelBooking(int bookingId)
        {
            await using var tx = await _context.Database.BeginTransactionAsync();

            var booking = await _context.Bookings
                .Include(b => b.Tickets).ThenInclude(t => t.Seat)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null)
            {
                TempData["Error"] = "Booking not found.";
                return RedirectToAction(nameof(Bookings));
            }

            if (booking.Status == BookingStatus.Cancelled)
            {
                TempData["Error"] = $"Booking {booking.Pnr} is already cancelled.";
                return RedirectToAction(nameof(Bookings));
            }

            booking.Status = BookingStatus.Cancelled;

            // Release both outbound and return seats (round-trip safe)
            foreach (var ticket in booking.Tickets)
            {
                if (ticket.Seat != null)
                {
                    ticket.Seat.Status = SeatStatus.Available;
                    ticket.Seat.LockedByUserId = null;
                    ticket.Seat.LockedUntil = null;
                }
            }

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["Success"] = $"Booking {booking.Pnr} cancelled and seat(s) released.";
            return RedirectToAction(nameof(Bookings));
        }
    }
}