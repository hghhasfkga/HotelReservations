using HotelReservation.Domain.Common;
using HotelReservation.Domain.Enums;

namespace HotelReservation.Domain.Entities;

public class Alert : Entity
{
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public AlertLevel Level { get; set; } = AlertLevel.Info;
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public int? ReservationId { get; set; }

    public Reservation? Reservation { get; set; }
}
