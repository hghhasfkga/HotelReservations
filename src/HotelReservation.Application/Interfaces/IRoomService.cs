using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;
using HotelReservation.Domain.Enums;

namespace HotelReservation.Application.Interfaces;

public interface IRoomService
{
    Task<PagedResult<RoomTypeDto>> GetRoomTypesAsync(PagedQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RoomTypeDto>> GetActiveRoomTypesAsync(CancellationToken cancellationToken = default);
    Task<RoomTypeDto?> GetRoomTypeAsync(int id, CancellationToken cancellationToken = default);
    Task<RoomTypeDto> CreateRoomTypeAsync(RoomTypeRequest request, CancellationToken cancellationToken = default);
    Task UpdateRoomTypeAsync(int id, RoomTypeRequest request, CancellationToken cancellationToken = default);
    Task DeleteRoomTypeAsync(int id, CancellationToken cancellationToken = default);

    Task<PagedResult<RoomDto>> GetRoomsAsync(PagedQuery query, CancellationToken cancellationToken = default);
    Task<RoomDto?> GetRoomAsync(int id, CancellationToken cancellationToken = default);
    Task<RoomDto> CreateRoomAsync(RoomRequest request, CancellationToken cancellationToken = default);
    Task UpdateRoomAsync(int id, RoomRequest request, CancellationToken cancellationToken = default);
    Task SetRoomStatusAsync(int id, RoomStatus status, CancellationToken cancellationToken = default);
    Task DeleteRoomAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RoomImageDto>> GetImagesAsync(int roomTypeId, CancellationToken cancellationToken = default);
    Task<RoomImageDto> AddImageAsync(RoomImageRequest request, CancellationToken cancellationToken = default);
    Task DeleteImageAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SeasonalRateDto>> GetRatesAsync(int roomTypeId, CancellationToken cancellationToken = default);
    Task<SeasonalRateDto> AddRateAsync(SeasonalRateRequest request, CancellationToken cancellationToken = default);
    Task DeleteRateAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AvailableRoomDto>> SearchAvailableAsync(
        DateTime checkIn,
        DateTime checkOut,
        int guests,
        CancellationToken cancellationToken = default);

    Task<decimal> GetNightlyPriceAsync(int roomTypeId, DateTime date, CancellationToken cancellationToken = default);
}
