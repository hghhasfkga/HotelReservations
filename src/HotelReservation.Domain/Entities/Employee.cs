using HotelReservation.Domain.Common;

namespace HotelReservation.Domain.Entities;

public class Employee : Entity
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
    public int? UserId { get; set; }

    public ApplicationUser? User { get; set; }
}
