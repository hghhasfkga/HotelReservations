using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;

namespace HotelReservation.Application.Interfaces;

public interface IReservationService
{
    Task<PagedResult<ReservationDto>> GetAllAsync(ReservationQuery query, CancellationToken cancellationToken = default);
    Task<PagedResult<ReservationDto>> GetByClientAsync(int clientId, PagedQuery query, CancellationToken cancellationToken = default);
    Task<ReservationDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ReservationDetailsDto?> GetDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<ReservationDto> CreateAsync(CreateReservationRequest request, int? createdByUserId, CancellationToken cancellationToken = default);
    Task<ReservationDto> ConfirmAsync(int id, CancellationToken cancellationToken = default);
    Task<ReservationDto> CheckInAsync(int id, CancellationToken cancellationToken = default);
    Task<ReservationDto> CheckOutAsync(int id, CancellationToken cancellationToken = default);
    Task<ReservationDto> CancelAsync(int id, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task<byte[]> GetQrCodeAsync(int id, CancellationToken cancellationToken = default);
    Task<byte[]> GetPdfAsync(int id, CancellationToken cancellationToken = default);
    Task<int> MarkExpiredPendingAsync(CancellationToken cancellationToken = default);
}
