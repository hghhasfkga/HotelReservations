using HotelReservation.Application.Common;
using HotelReservation.Application.Dtos;

namespace HotelReservation.Application.Interfaces;

public interface IClientService
{
    Task<PagedResult<ClientDto>> GetAllAsync(PagedQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ClientDto>> GetLookupAsync(CancellationToken cancellationToken = default);
    Task<ClientDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ClientCreationResult> CreateAsync(CreateClientRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(int id, UpdateClientRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
