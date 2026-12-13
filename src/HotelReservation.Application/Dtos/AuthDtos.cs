namespace HotelReservation.Application.Dtos;

public record LoginRequest(string Email, string Password, bool RememberMe = false);

public record RegisterRequest(string FullName, string Email, string Password, string Phone);

public record CreateStaffUserRequest(
    string FullName,
    string Email,
    string Password,
    string Role,
    int? EmployeeId = null);

public record CreateClientAccountRequest(
    int ClientId,
    string FullName,
    string Email,
    string? Phone,
    string? Password);

public record ClientAccountResult(
    bool Succeeded,
    string? Error,
    string Email,
    string Password)
{
    public static ClientAccountResult Failure(string error)
        => new(false, error, string.Empty, string.Empty);
}

public record UserAccountDto(
    int Id,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles,
    bool IsActive,
    int? EmployeeId,
    string? EmployeeName)
{
    public string RolesText => Roles.Count == 0 ? "-" : string.Join(", ", Roles);

    public string EmployeeText => EmployeeName ?? "-";

    public string StatusText => IsActive ? "Actif" : "Désactivé";
}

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
