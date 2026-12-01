using HotelReservation.Domain.Common;
using HotelReservation.Domain.Enums;

namespace HotelReservation.Domain.Entities;

public class Reservation : Entity
{
    public string Code { get; set; } = string.Empty;
    public int ClientId { get; set; }
    public int RoomId { get; set; }
    public DateTime CheckIn { get; set; }
    public DateTime CheckOut { get; set; }
    public int Guests { get; set; } = 1;
    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;
    public decimal TotalAmount { get; set; }
    public string? Notes { get; set; }
    public string QrToken { get; set; } = string.Empty;
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public int? CreatedByUserId { get; set; }

    public Client Client { get; set; } = null!;
    public Room Room { get; set; } = null!;
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
