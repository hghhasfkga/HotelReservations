using HotelReservation.Application.Dtos;

namespace HotelReservation.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthResult> RegisterClientAsync(RegisterRequest request, CancellationToken cancellationToken = default);
    Task<ClientAccountResult> CreateClientAccountAsync(CreateClientAccountRequest request, CancellationToken cancellationToken = default);
    Task DeleteClientAccountAsync(int clientId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserAccountDto>> GetStaffUsersAsync(CancellationToken cancellationToken = default);
    Task<AuthResult> CreateStaffUserAsync(CreateStaffUserRequest request, CancellationToken cancellationToken = default);
    Task SetUserActiveAsync(int userId, bool isActive, CancellationToken cancellationToken = default);
}
