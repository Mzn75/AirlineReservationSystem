using AirlineReservationSystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AirlineReservationSystem.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

        public DbSet<Airport> Airports => Set<Airport>();
        public DbSet<Flight> Flights => Set<Flight>();
        public DbSet<Seat> Seats => Set<Seat>();
        public DbSet<Booking> Bookings => Set<Booking>();
        public DbSet<Ticket> Tickets => Set<Ticket>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Airport
            builder.Entity<Airport>()
                .HasIndex(a => a.IataCode)
                .IsUnique();

            // Flight (Restrict prevents SQL Server multiple cascade paths)
            builder.Entity<Flight>()
                .HasIndex(f => f.FlightNumber)
                .IsUnique();

            builder.Entity<Flight>()
                .HasOne(f => f.OriginAirport)
                .WithMany()
                .HasForeignKey(f => f.OriginAirportId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Flight>()
                .HasOne(f => f.DestinationAirport)
                .WithMany()
                .HasForeignKey(f => f.DestinationAirportId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Flight>().Property(f => f.EconomyPrice).HasPrecision(18, 2);
            builder.Entity<Flight>().Property(f => f.BusinessPrice).HasPrecision(18, 2);

            // Seat
            builder.Entity<Seat>()
                .HasIndex(s => new { s.FlightId, s.SeatNumber })
                .IsUnique();

            builder.Entity<Seat>()
                .Property(s => s.RowVersion)
                .IsRowVersion();

            // Booking
            builder.Entity<Booking>()
                .HasIndex(b => b.Pnr)
                .IsUnique();

            builder.Entity<Booking>()
                .Property(b => b.TotalAmount)
                .HasPrecision(18, 2);

            builder.Entity<Booking>()
                .HasOne(b => b.Flight)
                .WithMany(f => f.Bookings)
                .HasForeignKey(b => b.FlightId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Booking>()
                .HasOne(b => b.ReturnFlight)
                .WithMany()
                .HasForeignKey(b => b.ReturnFlightId)
                .OnDelete(DeleteBehavior.Restrict);

            // Ticket
            builder.Entity<Ticket>()
                .HasIndex(t => t.TicketNumber)
                .IsUnique();

            builder.Entity<Ticket>()
                .Property(t => t.Fare)
                .HasPrecision(18, 2);

            builder.Entity<Ticket>()
                .HasOne(t => t.Booking)
                .WithMany(b => b.Tickets)
                .HasForeignKey(t => t.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Ticket>()
                .HasOne(t => t.Seat)
                .WithMany()
                .HasForeignKey(t => t.SeatId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}