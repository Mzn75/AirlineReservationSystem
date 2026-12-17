using AirlineReservationSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static AirlineReservationSystem.Models.Enums.Enums;

namespace AirlineReservationSystem.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

            await context.Database.MigrateAsync();

            // 1. Roles
            string[] roles = ["Admin", "Passenger"];
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // 2. Demo Users (matches Login.cshtml quick-fill buttons)
            await EnsureUserAsync(userManager, "admin@ejustair.com", "Admin@123",
                "E-JUST Operations", "OP000001", "Admin", 0);

            await EnsureUserAsync(userManager, "passenger@ejustair.com", "Pass@123",
                "Mazen Thobian", "A12345678", "Passenger", 1250);

            // 3. Seed 6 Hubs
            if (!await context.Airports.AnyAsync())
            {
                context.Airports.AddRange(
                    new Airport { IataCode = "HBE", Name = "Borg El Arab International", City = "Alexandria", Country = "Egypt" },
                    new Airport { IataCode = "CAI", Name = "Cairo International Airport", City = "Cairo", Country = "Egypt" },
                    new Airport { IataCode = "NRT", Name = "Narita International Airport", City = "Tokyo", Country = "Japan" },
                    new Airport { IataCode = "DAM", Name = "Damascus International Airport", City = "Damascus", Country = "Syria" },
                    new Airport { IataCode = "GAZ", Name = "Gaza International Airport", City = "Gaza", Country = "Palestine" },
                    new Airport { IataCode = "CPH", Name = "Copenhagen Airport", City = "Copenhagen", Country = "Denmark" }
                );
                await context.SaveChangesAsync();
            }

            // 4. Seed Flights & Cabin Seats
            if (!await context.Flights.AnyAsync())
            {
                var airports = await context.Airports.ToDictionaryAsync(a => a.IataCode, a => a.Id);

                var flights = new List<Flight>
        {
            new()
            {
                FlightNumber = "EJ-101",
                Aircraft = "Boeing 787-9 Dreamliner",
                OriginAirportId = airports["HBE"],
                DestinationAirportId = airports["NRT"],
                DepartureTime = new DateTime(2026, 12, 24, 8, 30, 0),
                ArrivalTime = new DateTime(2026, 12, 25, 3, 15, 0),
                EconomyPrice = 640m,
                BusinessPrice = 1850m
            },
            new()
            {
                FlightNumber = "EJ-204",
                Aircraft = "Airbus A321neo",
                OriginAirportId = airports["CAI"],
                DestinationAirportId = airports["DAM"],
                DepartureTime = new DateTime(2026, 12, 24, 14, 10, 0),
                ArrivalTime = new DateTime(2026, 12, 24, 15, 45, 0),
                EconomyPrice = 180m,
                BusinessPrice = 390m
            },
            new()
            {
                FlightNumber = "EJ-308",
                Aircraft = "Boeing 787-9 Dreamliner",
                OriginAirportId = airports["CAI"],
                DestinationAirportId = airports["CPH"],
                DepartureTime = new DateTime(2026, 12, 25, 10, 0, 0),
                ArrivalTime = new DateTime(2026, 12, 25, 14, 40, 0),
                EconomyPrice = 320m,
                BusinessPrice = 890m
            },
            new()
            {
                FlightNumber = "EJ-412",
                Aircraft = "Airbus A321neo",
                OriginAirportId = airports["HBE"],
                DestinationAirportId = airports["GAZ"],
                DepartureTime = new DateTime(2026, 12, 26, 6, 45, 0),
                ArrivalTime = new DateTime(2026, 12, 26, 7, 50, 0),
                EconomyPrice = 120m,
                BusinessPrice = 280m
            }
        };

                context.Flights.AddRange(flights);
                await context.SaveChangesAsync();

                // Generate 6 rows x 4 seats (A, B, C, D) = 24 seats per flight
                string[] cols = ["A", "B", "C", "D"];
                var seats = new List<Seat>();

                foreach (var flight in flights)
                {
                    for (int row = 1; row <= 6; row++)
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
                }

                context.Seats.AddRange(seats);
                await context.SaveChangesAsync();
            }
        }

        private static async Task EnsureUserAsync(
            UserManager<ApplicationUser> userManager,
            string email,
            string password,
            string fullName,
            string passport,
            string role,
            int loyaltyPoints)
        {
            var existing = await userManager.FindByEmailAsync(email);
            if (existing != null) return;

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                PassportNumber = passport,
                LoyaltyPoints = loyaltyPoints
            };

            var result = await userManager.CreateAsync(user, password);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(user, role);
            }
        }
    }
}