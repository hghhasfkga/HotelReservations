using HotelReservation.Domain.Entities;
using HotelReservation.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HotelReservation.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();

        await context.Database.EnsureCreatedAsync(cancellationToken);

        foreach (var roleName in new[]
                 {
                     nameof(UserRole.Admin),
                     nameof(UserRole.Manager),
                     nameof(UserRole.Receptionist),
                     nameof(UserRole.Client)
                 })
        {
            if (!await roles.RoleExistsAsync(roleName))
            {
                await roles.CreateAsync(new IdentityRole<int>(roleName));
            }
        }

        if (await users.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var client1 = new Client
        {
            FirstName = "Ahmed", LastName = "Benali", Email = "ahmed.benali@example.com",
            Phone = "0612345678", IdentityNumber = "AB123456", City = "Casablanca"
        };
        var client2 = new Client
        {
            FirstName = "Sarah", LastName = "El Idrissi", Email = "sarah.idrissi@example.com",
            Phone = "0623456789", IdentityNumber = "SE654321", City = "Rabat"
        };
        var client3 = new Client
        {
            FirstName = "Youssef", LastName = "Alami", Email = "youssef.alami@example.com",
            Phone = "0634567890", City = "Marrakech"
        };
        context.Clients.AddRange(client1, client2, client3);
        await context.SaveChangesAsync(cancellationToken);

        var standard = new RoomType
        {
            Name = "Standard", Description = "Chambre confortable avec lit double et WiFi.",
            Capacity = 2, BasePrice = 650m, SizeSqm = 22m
        };
        var doubleRoom = new RoomType
        {
            Name = "Double", Description = "Chambre spacieuse avec petit déjeuner inclus.",
            Capacity = 3, BasePrice = 950m, SizeSqm = 30m
        };
        var suite = new RoomType
        {
            Name = "Suite", Description = "Suite luxueuse avec salon et vue panoramique.",
            Capacity = 4, BasePrice = 1500m, SizeSqm = 55m
        };
        context.RoomTypes.AddRange(standard, doubleRoom, suite);
        await context.SaveChangesAsync(cancellationToken);

        context.RoomImages.AddRange(
            new RoomImage { RoomTypeId = standard.Id, FileName = "room-standard.jpg", Url = "/images/room-standard.jpg", Caption = "Chambre Standard", IsPrimary = true },
            new RoomImage { RoomTypeId = doubleRoom.Id, FileName = "room-double.jpg", Url = "/images/room-double.jpg", Caption = "Chambre Double", IsPrimary = true },
            new RoomImage { RoomTypeId = suite.Id, FileName = "room-suite.jpg", Url = "/images/room-suite.jpg", Caption = "Suite", IsPrimary = true });

        context.SeasonalRates.Add(new SeasonalRate
        {
            RoomTypeId = suite.Id,
            Name = "Haute saison",
            StartDate = new DateTime(DateTime.Today.Year, 6, 1),
            EndDate = new DateTime(DateTime.Today.Year, 9, 30),
            Price = 1800m
        });

        var rooms = new List<Room>();
        for (var number = 101; number <= 104; number++)
        {
            rooms.Add(new Room { Number = number.ToString(), Floor = 1, RoomTypeId = standard.Id });
        }

        for (var number = 201; number <= 204; number++)
        {
            rooms.Add(new Room { Number = number.ToString(), Floor = 2, RoomTypeId = doubleRoom.Id });
        }

        rooms.Add(new Room { Number = "301", Floor = 3, RoomTypeId = suite.Id });
        rooms.Add(new Room { Number = "302", Floor = 3, RoomTypeId = suite.Id });
        context.Rooms.AddRange(rooms);
        await context.SaveChangesAsync(cancellationToken);

        var reservation1 = new Reservation
        {
            Code = $"RES-{DateTime.Today:yyyyMMdd}-0001",
            ClientId = client1.Id,
            RoomId = rooms[0].Id,
            CheckIn = DateTime.Today.AddDays(2),
            CheckOut = DateTime.Today.AddDays(5),
            Guests = 2,
            Status = ReservationStatus.Confirmed,
            TotalAmount = 1950m,
            QrToken = Guid.NewGuid().ToString("N"),
            ConfirmedAt = DateTime.UtcNow
        };
        var reservation2 = new Reservation
        {
            Code = $"RES-{DateTime.Today:yyyyMMdd}-0002",
            ClientId = client2.Id,
            RoomId = rooms[4].Id,
            CheckIn = DateTime.Today.AddDays(-1),
            CheckOut = DateTime.Today.AddDays(2),
            Guests = 2,
            Status = ReservationStatus.CheckedIn,
            TotalAmount = 2850m,
            QrToken = Guid.NewGuid().ToString("N"),
            ConfirmedAt = DateTime.UtcNow.AddDays(-2)
        };
        rooms[4].Status = RoomStatus.Occupied;

        context.Reservations.AddRange(reservation1, reservation2);
        await context.SaveChangesAsync(cancellationToken);

        context.Payments.AddRange(
            new Payment
            {
                ReservationId = reservation1.Id, Amount = 500m, Method = PaymentMethod.Card,
                Status = PaymentStatus.Paid, PaidAt = DateTime.UtcNow, TransactionReference = "TRX-1001"
            },
            new Payment
            {
                ReservationId = reservation1.Id, Amount = 1450m, Method = PaymentMethod.Cash,
                Status = PaymentStatus.Pending
            });
        context.Alerts.AddRange(
            new Alert
            {
                Title = "Nouvelle réservation",
                Message = $"La réservation {reservation1.Code} attend une confirmation.",
                Level = AlertLevel.Info,
                ReservationId = reservation1.Id
            },
            new Alert
            {
                Title = "Paiement en attente",
                Message = "Un paiement de 1450 MAD est en attente de régularisation.",
                Level = AlertLevel.Warning,
                ReservationId = reservation1.Id
            });
        context.Employees.AddRange(
            new Employee { FirstName = "Karim", LastName = "Mansouri", Position = "Directeur", Phone = "0661122334" },
            new Employee { FirstName = "Nadia", LastName = "Bennani", Position = "Réceptionniste", Phone = "0661122335" });

        await context.SaveChangesAsync(cancellationToken);

        var accounts = new (string Email, string Password, string FullName, string Role, int? ClientId)[]
        {
            ("admin@hotel.demo", "Admin@123", "Karim Mansouri", nameof(UserRole.Admin), null),
            ("manager@hotel.demo", "Manager@123", "Nadia Bennani", nameof(UserRole.Manager), null),
            ("reception@hotel.demo", "Reception@123", "Réception Hôtel", nameof(UserRole.Receptionist), null),
            ("client@hotel.demo", "Client@123", "Ahmed Benali", nameof(UserRole.Client), client1.Id)
        };

        foreach (var account in accounts)
        {
            var user = new ApplicationUser
            {
                UserName = account.Email,
                Email = account.Email,
                FullName = account.FullName,
                EmailConfirmed = true,
                ClientId = account.ClientId
            };

            var result = await users.CreateAsync(user, account.Password);
            if (result.Succeeded)
            {
                await users.AddToRoleAsync(user, account.Role);
            }
        }

        var admin = await users.FindByEmailAsync("admin@hotel.demo");
        if (admin is not null)
        {
            var director = await context.Employees.FirstAsync(e => e.Position == "Directeur", cancellationToken);
            director.UserId = admin.Id;
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
