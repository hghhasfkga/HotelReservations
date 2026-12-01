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
    string? City);

public record UpdateClientRequest(
    string FirstName,
    string LastName,
    string Email,
    string Phone,
    string? IdentityNumber,
    string? Address,
    string? City);
