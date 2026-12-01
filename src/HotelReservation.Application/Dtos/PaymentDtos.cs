using HotelReservation.Domain.Enums;

namespace HotelReservation.Application.Dtos;

public record PaymentDto(
    int Id,
    int ReservationId,
    string ReservationCode,
    decimal Amount,
    PaymentMethod Method,
    PaymentStatus Status,
    string? TransactionReference,
    DateTime? PaidAt,
    DateTime CreatedAt);

public record PaymentRequest(
    int ReservationId,
    decimal Amount,
    PaymentMethod Method,
    string? TransactionReference,
    string? Notes);
