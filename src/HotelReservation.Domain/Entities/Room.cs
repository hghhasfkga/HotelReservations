using HotelReservation.Domain.Common;
using HotelReservation.Domain.Enums;

namespace HotelReservation.Domain.Entities;

public class Room : Entity
{
    public string Number { get; set; } = string.Empty;
    public int Floor { get; set; }
    public int RoomTypeId { get; set; }
    public RoomStatus Status { get; set; } = RoomStatus.Available;
    public bool IsActive { get; set; } = true;
    public string? Notes { get; set; }

    public RoomType RoomType { get; set; } = null!;
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
