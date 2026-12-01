using HotelReservation.Domain.Common;
using HotelReservation.Domain.Enums;

namespace HotelReservation.Domain.Entities;

public class Payment : Entity
{
    public int ReservationId { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public string? TransactionReference { get; set; }
    public DateTime? PaidAt { get; set; }
    public string? Notes { get; set; }

    public Reservation Reservation { get; set; } = null!;
}
