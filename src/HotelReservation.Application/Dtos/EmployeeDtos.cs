namespace HotelReservation.Application.Dtos;

public record EmployeeDto(
    int Id,
    string FirstName,
    string LastName,
    string Position,
    string? Phone,
    bool IsActive,
    int? UserId,
    DateTime CreatedAt)
{
    public string FullName => $"{FirstName} {LastName}".Trim();
}

public record CreateEmployeeRequest(
    string FirstName,
    string LastName,
    string Position,
    string? Phone,
    bool IsActive = true);

public record UpdateEmployeeRequest(
    string FirstName,
    string LastName,
    string Position,
    string? Phone,
    bool IsActive);
