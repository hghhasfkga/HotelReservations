using HotelReservation.Domain.Common;

namespace HotelReservation.Domain.Entities;

public class Client : Entity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? IdentityNumber { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Notes { get; set; }

    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
