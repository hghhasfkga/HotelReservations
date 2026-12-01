using HotelReservation.Domain.Enums;

namespace HotelReservation.Application.Dtos;

public record AlertDto(
    int Id,
    string Title,
    string Message,
    AlertLevel Level,
    bool IsRead,
    int? ReservationId,
    DateTime CreatedAt);

public record AlertRequest(
    string Title,
    string Message,
    AlertLevel Level,
    int? ReservationId = null);
