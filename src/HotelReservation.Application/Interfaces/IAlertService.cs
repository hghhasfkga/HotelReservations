using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;

namespace HotelReservation.Application.Interfaces;

public interface IAlertService
{
    Task<PagedResult<AlertDto>> GetAllAsync(PagedQuery query, bool unreadOnly, CancellationToken cancellationToken = default);
    Task<AlertDto> CreateAsync(AlertRequest request, CancellationToken cancellationToken = default);
    Task MarkAsReadAsync(int id, CancellationToken cancellationToken = default);
    Task MarkAllAsReadAsync(CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
