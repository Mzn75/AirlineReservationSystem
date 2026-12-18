using AirlineReservationSystem.Data;
using AirlineReservationSystem.Models;
using AirlineReservationSystem.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using static AirlineReservationSystem.Models.Enums;

namespace AirlineReservationSystem.Controllers
{
    public class ReservationController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private const int SeatLockMinutes = 10;
        public ReservationController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
        
        // Helping Methods & Variables
        private static bool IsSeatFree(Seat s, DateTime now) =>
            s.Status == SeatStatus.Available || (s.Status == SeatStatus.Locked && s.LockedUntil <= now);

        private static string GenerateCode(string prefix, int randomLength)
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var buffer = new char[randomLength];
            for (int i = 0; i < randomLength; i++)
                buffer[i] = chars[RandomNumberGenerator.GetInt32(chars.Length)];

            return prefix + new string(buffer);
        }

        // Search Flights - Accessible for all users
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Search(string? origin,
                                                string? destination,
                                                DateTime? departureDate,
                                                DateTime? returnDate,
                                                string? tripType = "oneway",
                                                int? outboundFlightId = null,
                                                int? outboundSeatId = null)
        {
            var now = DateTime.UtcNow;
            var normalizedTrip = string.Equals(tripType, "roundtrip", StringComparison.OrdinalIgnoreCase) ? "roundtrip" : "oneway";

            var query = _context.Flights
                .AsNoTracking()
                .Include(f => f.OriginAirport)
                .Include(f => f.DestinationAirport)
                .Include(f => f.Seats)
                .Where(f => f.IsActive);

            if (!string.IsNullOrWhiteSpace(origin))
                query = query.Where(f => f.OriginAirport.IataCode == origin.ToUpper());

            if (!string.IsNullOrWhiteSpace(destination))
                query = query.Where(f => f.DestinationAirport.IataCode == destination.ToUpper());

            if (departureDate.HasValue)
            {
                var start = departureDate.Value.Date;
                var end = start.AddDays(1);
                query = query.Where(f => f.DepartureTime >= start && f.DepartureTime < end);
            }

            var flights = await query.OrderBy(f => f.DepartureTime).ToListAsync();

            var vm = new FlightSearchViewModel
            {
                Origin = origin?.ToUpper(),
                Destination = destination?.ToUpper(),
                DepartureDate = departureDate,
                ReturnDate = returnDate,
                TripType = normalizedTrip,
                OutboundFlightId = outboundFlightId,
                OutboundSeatId = outboundSeatId,
                Airports = await _context.Airports.AsNoTracking().OrderBy(a => a.IataCode).ToListAsync(),
                Flights = flights.Select(f => new FlightResultItem
                {
                    Flight = f,
                    AvailableEconomySeats = f.Seats.Count(s => s.CabinClass == CabinClass.Economy && IsSeatFree(s, now)),
                    AvailableBusinessSeats = f.Seats.Count(s => s.CabinClass == CabinClass.Business && IsSeatFree(s, now))
                }).ToList()
            };

            // If browsing initial round-trip results, also load matching return flights
            if (normalizedTrip == "roundtrip" && !outboundFlightId.HasValue && !string.IsNullOrWhiteSpace(origin) && !string.IsNullOrWhiteSpace(destination))
            {
                var retQuery = _context.Flights
                    .AsNoTracking()
                    .Include(f => f.OriginAirport)
                    .Include(f => f.DestinationAirport)
                    .Include(f => f.Seats)
                    .Where(f => f.IsActive
                             && f.OriginAirport.IataCode == destination.ToUpper()
                             && f.DestinationAirport.IataCode == origin.ToUpper());

                if (returnDate.HasValue)
                {
                    var rStart = returnDate.Value.Date;
                    var rEnd = rStart.AddDays(1);
                    retQuery = retQuery.Where(f => f.DepartureTime >= rStart && f.DepartureTime < rEnd);
                }

                var returnFlights = await retQuery.OrderBy(f => f.DepartureTime).ToListAsync();
                vm.ReturnFlights = returnFlights.Select(f => new FlightResultItem
                {
                    Flight = f,
                    AvailableEconomySeats = f.Seats.Count(s => s.CabinClass == CabinClass.Economy && IsSeatFree(s, now)),
                    AvailableBusinessSeats = f.Seats.Count(s => s.CabinClass == CabinClass.Business && IsSeatFree(s, now))
                }).ToList();
            }

            return View(vm);
        }

        // Schedule Page - Accessible for all users
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Schedule()
        {
            var flights = await _context.Flights
                .AsNoTracking()
                .Include(f => f.OriginAirport)
                .Include(f => f.DestinationAirport)
                .Where(f => f.IsActive)
                .OrderBy(f => f.DepartureTime)
                .ToListAsync();

            return View(flights);
        }

        // Booking Lookup - Accessible for all users
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Lookup(string? pnr, string? email)
        {
            var vm = new BookingLookupViewModel
            {
                Pnr = pnr?.Trim().ToUpper(),
                Email = email?.Trim(),
                Searched = !string.IsNullOrWhiteSpace(pnr) || !string.IsNullOrWhiteSpace(email)
            };

            if (vm.Searched && !string.IsNullOrWhiteSpace(vm.Pnr) && !string.IsNullOrWhiteSpace(vm.Email))
            {
                vm.Booking = await _context.Bookings
                    .AsNoTracking()
                    .Include(b => b.User)
                    .Include(b => b.Flight).ThenInclude(f => f.OriginAirport)
                    .Include(b => b.Flight).ThenInclude(f => f.DestinationAirport)
                    .Include(b => b.ReturnFlight!).ThenInclude(f => f.OriginAirport)
                    .Include(b => b.ReturnFlight!).ThenInclude(f => f.DestinationAirport)
                    .Include(b => b.Tickets).ThenInclude(t => t.Seat)
                    .FirstOrDefaultAsync(b =>
                        b.Pnr == vm.Pnr &&
                        b.User.Email!.ToLower() == vm.Email.ToLower());
            }

            return View(vm);
        }

        // Interactive Seat Map - Accessible only for Auth users
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> SelectSeat(int flightId,
                                                    string? tripType = "oneway",
                                                    DateTime? returnDate = null,
                                                    int? outboundFlightId = null,
                                                    int? outboundSeatId = null)
        {
            var userId = _userManager.GetUserId(User)!;
            var now = DateTime.UtcNow;

            var flight = await _context.Flights
                .Include(f => f.OriginAirport)
                .Include(f => f.DestinationAirport)
                .Include(f => f.Seats)
                .FirstOrDefaultAsync(f => f.Id == flightId && f.IsActive);

            if (flight == null)
            {
                TempData["Error"] = "Flight not found.";
                return RedirectToAction(nameof(Search));
            }

            var alreadyBooked = await _context.Bookings
                .AsNoTracking()
                .AnyAsync(b => b.FlightId == flightId
                            && b.UserId == userId
                            && b.Status == BookingStatus.Confirmed);

            if (alreadyBooked)
            {
                TempData["Error"] = $"You already have a confirmed booking on this flight.";
                return RedirectToAction(nameof(MyBookings));
            }

            // Release any expired locks on this flight
            var expired = flight.Seats
                .Where(s => s.Status == SeatStatus.Locked && s.LockedUntil <= now)
                .ToList();

            if (expired.Count > 0)
            {
                foreach (var s in expired)
                {
                    s.Status = SeatStatus.Available;
                    s.LockedUntil = null;
                    s.LockedByUserId = null;
                }
                await _context.SaveChangesAsync();
            }

            var myLock = flight.Seats.FirstOrDefault(s =>
                s.Status == SeatStatus.Locked && s.LockedByUserId == userId);

            var vm = new SeatMapViewModel
            {
                Flight = flight,
                Seats = flight.Seats
                        .OrderBy(s => int.Parse(s.SeatNumber[..^1]))
                        .ThenBy(s => s.SeatNumber[^1])
                        .ToList(),
                        CurrentUserId = userId,
                        MyLockedSeatId = myLock?.Id,
                        MyLockExpiresAtUtc = myLock?.LockedUntil,
                        TripType = string.Equals(tripType, "roundtrip", StringComparison.OrdinalIgnoreCase) ? "roundtrip" : "oneway",
                        ReturnDate = returnDate,
                        OutboundFlightId = outboundFlightId,
                        OutboundSeatId = outboundSeatId
            };

            // If selecting the return load outbound summary for the sidebar
            if (outboundFlightId.HasValue && outboundSeatId.HasValue)
            {
                var outFlight = await _context.Flights.AsNoTracking().FirstOrDefaultAsync(f => f.Id == outboundFlightId.Value);
                var outSeat = await _context.Seats.AsNoTracking().FirstOrDefaultAsync(s => s.Id == outboundSeatId.Value);

                if (outFlight == null || outSeat == null || outSeat.LockedByUserId != userId || outSeat.LockedUntil <= now)
                {
                    TempData["Error"] = "Your outbound seat hold has expired. Please start again.";
                    return RedirectToAction(nameof(SelectSeat), new { flightId = outboundFlightId.Value, tripType = "roundtrip", returnDate });
                }

                vm.OutboundFlightNumber = outFlight.FlightNumber;
                vm.OutboundSeatNumber = outSeat.SeatNumber;
                vm.OutboundFare = outSeat.CabinClass == CabinClass.Business ? outFlight.BusinessPrice : outFlight.EconomyPrice;
            }

            return View(vm);
        }

        // 10 Minutes Seat Lock
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LockSeat(int flightId, int seatId)
        {
            var userId = _userManager.GetUserId(User)!;
            var now = DateTime.UtcNow;

            var seat = await _context.Seats
                .FirstOrDefaultAsync(s => s.Id == seatId && s.FlightId == flightId);

            if (seat == null)
                return NotFound(new { ok = false, message = "Seat not found." });

            if (seat.Status == SeatStatus.Occupied)
                return Conflict(new { ok = false, message = "Seat is already occupied." });

            if (seat.Status == SeatStatus.Locked && seat.LockedUntil > now && seat.LockedByUserId != userId)
                return Conflict(new { ok = false, message = "Seat is currently held by another passenger." });

            // Release any previous active lock held by this user on the same flight
            var previousLocks = await _context.Seats
                .Where(s => s.FlightId == flightId && s.Id != seatId &&
                            s.Status == SeatStatus.Locked && s.LockedByUserId == userId)
                .ToListAsync();

            foreach (var prev in previousLocks)
            {
                prev.Status = SeatStatus.Available;
                prev.LockedUntil = null;
                prev.LockedByUserId = null;
            }

            seat.Status = SeatStatus.Locked;
            seat.LockedByUserId = userId;
            seat.LockedUntil = now.AddMinutes(SeatLockMinutes);

            var alreadyBooked = await _context.Bookings
                .AsNoTracking()
                .AnyAsync(b => b.FlightId == flightId
                            && b.UserId == userId
                            && b.Status == BookingStatus.Confirmed);

            if (alreadyBooked)
                return Conflict(new { ok = false, message = "You already have a confirmed booking on this flight." });

            try
            {
                await _context.SaveChangesAsync();
                return Ok(new
                {
                    ok = true,
                    seatId = seat.Id,
                    seatNumber = seat.SeatNumber,
                    cabin = seat.CabinClass.ToString(),
                    expiresAtUtc = seat.LockedUntil.Value.ToString("o")
                });
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new { ok = false, message = "Another passenger just selected this seat. Please pick another." });
            }
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChooseReturnFlight(int outboundFlightId, int outboundSeatId, DateTime? returnDate)
        {
            var userId = _userManager.GetUserId(User)!;
            var now = DateTime.UtcNow;

            var outFlight = await _context.Flights
                .AsNoTracking()
                .Include(f => f.OriginAirport)
                .Include(f => f.DestinationAirport)
                .FirstOrDefaultAsync(f => f.Id == outboundFlightId && f.IsActive);

            var outSeat = await _context.Seats
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == outboundSeatId && s.FlightId == outboundFlightId);

            if (outFlight == null || outSeat == null || outSeat.Status != SeatStatus.Locked || outSeat.LockedByUserId != userId || outSeat.LockedUntil <= now)
            {
                TempData["Error"] = "Your outbound seat hold expired. Please select your seat again.";
                return RedirectToAction(nameof(SelectSeat), new { flightId = outboundFlightId, tripType = "roundtrip", returnDate });
            }

            // Redirect to Search reversed (Destination -> Origin) carrying outbound IDs
            return RedirectToAction(nameof(Search), new
            {
                origin = outFlight.DestinationAirport.IataCode,
                destination = outFlight.OriginAirport.IataCode,
                departureDate = returnDate,
                tripType = "roundtrip",
                outboundFlightId = outFlight.Id,
                outboundSeatId = outSeat.Id
            });
        }

        // Confirm Booking & Issue Tickets
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmBooking(ConfirmBookingViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            var now = DateTime.UtcNow;
            bool isRoundTrip = model.ReturnFlightId.HasValue && model.ReturnSeatId.HasValue;

            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var flight = await _context.Flights.FirstOrDefaultAsync(f => f.Id == model.FlightId && f.IsActive);
                var seat = await _context.Seats.FirstOrDefaultAsync(s => s.Id == model.SeatId && s.FlightId == model.FlightId);

                if (flight == null || seat == null)
                {
                    TempData["Error"] = "Flight or seat could not be found.";
                    return RedirectToAction(nameof(Search));
                }

                var alreadyBooked = await _context.Bookings
                        .AnyAsync(b => b.FlightId == model.FlightId
                        && b.UserId == user.Id
                        && b.Status == BookingStatus.Confirmed);

                if (alreadyBooked)
                {
                    await tx.RollbackAsync();
                    TempData["Error"] = "You already have a confirmed booking on this flight.";
                    return RedirectToAction(nameof(MyBookings));
                }

                bool holdsLock = seat.Status == SeatStatus.Locked &&
                                 seat.LockedByUserId == user.Id &&
                                 seat.LockedUntil > now;

                if (!holdsLock)
                {
                    TempData["Error"] = "Your seat hold has expired. Please select a seat again.";
                    return RedirectToAction(nameof(SelectSeat), new { flightId = flight.Id });
                }

                // Return Flight
                Flight? returnFlight = null;
                Seat? returnSeat = null;
                decimal returnFare = 0m;

                if (isRoundTrip)
                {
                    returnFlight = await _context.Flights.FirstOrDefaultAsync(f => f.Id == model.ReturnFlightId!.Value && f.IsActive);
                    returnSeat = await _context.Seats.FirstOrDefaultAsync(s => s.Id == model.ReturnSeatId!.Value && s.FlightId == model.ReturnFlightId!.Value);

                    if (returnFlight == null || returnSeat == null)
                    {
                        await tx.RollbackAsync();
                        TempData["Error"] = "Return flight or seat could not be found.";
                        return RedirectToAction(nameof(Search));
                    }

                    bool holdsRetLock = returnSeat.Status == SeatStatus.Locked &&
                                        returnSeat.LockedByUserId == user.Id &&
                                        returnSeat.LockedUntil > now;

                    if (!holdsRetLock)
                    {
                        await tx.RollbackAsync();
                        TempData["Error"] = "Your return seat hold has expired. Please select your return seat again.";
                        return RedirectToAction(nameof(SelectSeat), new
                        {
                            flightId = returnFlight.Id,
                            tripType = "roundtrip",
                            outboundFlightId = flight.Id,
                            outboundSeatId = seat.Id
                        });
                    }

                    returnFare = returnSeat.CabinClass == CabinClass.Business ? returnFlight.BusinessPrice : returnFlight.EconomyPrice;
                }

                var fare = seat.CabinClass == CabinClass.Business ? flight.BusinessPrice : flight.EconomyPrice;
                var totalAmount = fare + returnFare;
                var pnr = GenerateCode("EJ", 4);
                var ticketNo = $"EJ-{DateTime.UtcNow:yyMM}-{RandomNumberGenerator.GetInt32(1000, 9999)}";
                var passengerName = string.IsNullOrWhiteSpace(model.PassengerName) ? user.FullName : model.PassengerName.Trim();
                var passportNo = string.IsNullOrWhiteSpace(model.PassportNumber) ? user.PassportNumber : model.PassportNumber.Trim().ToUpper();

                // Occupy seat
                seat.Status = SeatStatus.Occupied;
                seat.LockedUntil = null;
                seat.LockedByUserId = null;

                var booking = new Booking
                {
                    Pnr = pnr,
                    UserId = user.Id,
                    FlightId = flight.Id,
                    ReturnFlightId = returnFlight?.Id,
                    TotalAmount = totalAmount,
                    Status = BookingStatus.Confirmed,
                    PaymentReference = $"PAY-{GenerateCode("", 8)}",
                    PaidAt = now,
                    CreatedAt = now
                };

                var ticket = new Ticket
                {
                    TicketNumber = ticketNo,
                    Booking = booking,
                    SeatId = seat.Id,
                    PassengerName = string.IsNullOrWhiteSpace(model.PassengerName) ? user.FullName : model.PassengerName.Trim(),
                    PassportNumber = string.IsNullOrWhiteSpace(model.PassportNumber) ? user.PassportNumber : model.PassportNumber.Trim().ToUpper(),
                    CabinClass = seat.CabinClass,
                    Fare = fare,
                    IssuedAt = now
                };

                _context.Bookings.Add(booking);
                _context.Tickets.Add(ticket);

                if (isRoundTrip && returnSeat != null)
                {
                    returnSeat.Status = SeatStatus.Occupied;
                    returnSeat.LockedUntil = null;
                    returnSeat.LockedByUserId = null;

                    var retTicket = new Ticket
                    {
                        TicketNumber = $"EJ-{DateTime.UtcNow:yyMM}-{RandomNumberGenerator.GetInt32(1000, 9999)}",
                        Booking = booking,
                        SeatId = returnSeat.Id,
                        PassengerName = passengerName,
                        PassportNumber = passportNo,
                        CabinClass = returnSeat.CabinClass,
                        Fare = returnFare,
                        IssuedAt = now
                    };

                    _context.Tickets.Add(retTicket);
                }

                // Award EJ Miles (10% of total fare as points)
                user.LoyaltyPoints += (int)Math.Round(totalAmount * 0.10m);

                await _context.SaveChangesAsync();
                await tx.CommitAsync();

                TempData["Success"] = isRoundTrip ? $"Round-trip booking confirmed! PNR: {pnr}" : $"Booking confirmed! PNR: {pnr}";
                return RedirectToAction(nameof(MyBookings));
            }
            catch (DbUpdateConcurrencyException)
            {
                await tx.RollbackAsync();
                TempData["Error"] = "That seat was updated by another request. Please try again.";
                return RedirectToAction(nameof(SelectSeat), new { flightId = model.FlightId });
            }
        }

        // My Bookings
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> MyBookings()
        {
            var userId = _userManager.GetUserId(User)!;

            var bookings = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Flight).ThenInclude(f => f.OriginAirport)
                .Include(b => b.Flight).ThenInclude(f => f.DestinationAirport)
                .Include(b => b.ReturnFlight!).ThenInclude(f => f.OriginAirport)
                .Include(b => b.ReturnFlight!).ThenInclude(f => f.DestinationAirport)
                .Include(b => b.Tickets).ThenInclude(t => t.Seat)
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();

            return View(bookings);
        }

        // Cancel Booking
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelBooking(int bookingId)
        {
            var userId = _userManager.GetUserId(User)!;

            var booking = await _context.Bookings
                .Include(b => b.Tickets).ThenInclude(t => t.Seat)
                .FirstOrDefaultAsync(b => b.Id == bookingId && b.UserId == userId);

            if (booking == null || booking.Status == BookingStatus.Cancelled)
            {
                TempData["Error"] = "Booking not found or already cancelled.";
                return RedirectToAction(nameof(MyBookings));
            }

            booking.Status = BookingStatus.Cancelled;

            foreach (var ticket in booking.Tickets)
            {
                ticket.Seat.Status = SeatStatus.Available;
                ticket.Seat.LockedUntil = null;
                ticket.Seat.LockedByUserId = null;
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"Booking {booking.Pnr} cancelled and seat released.";
            return RedirectToAction(nameof(MyBookings));
        }
    }
}
