using HotelReservation.Application.Dtos;

namespace HotelReservation.Application.Interfaces;

public interface IAuthService
{
    Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
    Task<AuthResult> RegisterClientAsync(RegisterRequest request, CancellationToken cancellationToken = default);
}
