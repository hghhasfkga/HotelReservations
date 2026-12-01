namespace HotelReservation.Application.Dtos;

public record LoginRequest(string Email, string Password, bool RememberMe = false);

public record RegisterRequest(string FullName, string Email, string Password, string Phone);

public record AuthResult(
    bool Succeeded,
    string? Error,
    int UserId,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles)
{
    public static AuthResult Failure(string error)
        => new(false, error, 0, string.Empty, string.Empty, Array.Empty<string>());
}
