using HotelReservation.Domain.Enums;

namespace HotelReservation.Application.Dtos;

public record RoomImageDto(
    int Id,
    int RoomTypeId,
    string FileName,
    string? Url,
    string? Caption,
    bool IsPrimary);

public record SeasonalRateDto(
    int Id,
    int RoomTypeId,
    string Name,
    DateTime StartDate,
    DateTime EndDate,
    decimal Price);

public record RoomTypeDto(
    int Id,
    string Name,
    string? Description,
    int Capacity,
    decimal BasePrice,
    decimal? SizeSqm,
    bool IsActive,
    int RoomsCount,
    IReadOnlyList<RoomImageDto> Images,
    IReadOnlyList<SeasonalRateDto> SeasonalRates);

public record RoomDto(
    int Id,
    string Number,
    int Floor,
    int RoomTypeId,
    string RoomTypeName,
    RoomStatus Status,
    bool IsActive,
    string? Notes);

public record AvailableRoomDto(
    int RoomId,
    string RoomNumber,
    int RoomTypeId,
    string RoomTypeName,
    int Capacity,
    decimal NightlyPrice,
    RoomStatus Status);

public record RoomTypeRequest(
    string Name,
    string? Description,
    int Capacity,
    decimal BasePrice,
    decimal? SizeSqm,
    bool IsActive);

public record RoomRequest(
    string Number,
    int Floor,
    int RoomTypeId,
    RoomStatus Status,
    bool IsActive,
    string? Notes);

public record RoomImageRequest(
    int RoomTypeId,
    string FileName,
    string? Url,
    string? Caption,
    bool IsPrimary);

public record SeasonalRateRequest(
    int RoomTypeId,
    string Name,
    DateTime StartDate,
    DateTime EndDate,
    decimal Price);
