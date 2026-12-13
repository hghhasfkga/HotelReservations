namespace HotelReservation.Application.Dtos;

public record ClientDto(
    int Id,
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string? IdentityNumber,
    string? Address,
    string? City,
    DateTime CreatedAt)
{
    public string FullName => $"{FirstName} {LastName}".Trim();
}

public record CreateClientRequest(
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string? IdentityNumber,
    string? Address,
    string? City,
    bool CreateWebAccount = true,
    string? Password = null);

public record ClientCreationResult(
    ClientDto Client,
    bool AccountCreated,
    string? AccountEmail,
    string? AccountPassword);

public record UpdateClientRequest(
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string? IdentityNumber,
    string? Address,
    string? City);
