using HotelReservation.Application.Common;
using HotelReservation.Domain.Enums;

namespace HotelReservation.Application.Dtos;

public class ReservationQuery : PagedQuery
{
    public int? ClientId { get; set; }
    public ReservationStatus? Status { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}

public record ReservationDto(
    int Id,
    string Code,
    int ClientId,
    string ClientName,
    string ClientEmail,
    int RoomId,
    string RoomNumber,
    string RoomTypeName,
    DateTime CheckIn,
    DateTime CheckOut,
    int Guests,
    ReservationStatus Status,
    decimal TotalAmount,
    string QrToken,
    DateTime CreatedAt);

public record ReservationDetailsDto(
    int Id,
    string Code,
    ClientDto Client,
    string RoomNumber,
    string RoomTypeName,
    int Floor,
    DateTime CheckIn,
    DateTime CheckOut,
    int Guests,
    ReservationStatus Status,
    decimal TotalAmount,
    string? Notes,
    string QrToken,
    IReadOnlyList<PaymentDto> Payments,
    DateTime CreatedAt);

public record CreateReservationRequest(
    int ClientId,
    int RoomId,
    DateTime CheckIn,
    DateTime CheckOut,
    int Guests,
    string? Notes);
